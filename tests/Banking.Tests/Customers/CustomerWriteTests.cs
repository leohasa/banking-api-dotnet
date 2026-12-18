using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Banking.Tests.Support;
using Dapper;
using Npgsql;

namespace Banking.Tests.Customers;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class CustomerWriteTests(BankingApiFactory api)
{
    [Test]
    public async Task EditNormalizesNewValuesAndAllowsUnchangedEmail()
    {
        using var client = api.CreateClient();
        var original = UniqueEmail.For("edit.original");
        var updated = UniqueEmail.For("edit.updated");
        var id = await CustomerTestRequests.CreateAsync(client, "Original", original);
        var path = $"/api/customers/{id}";
        using var response = await client.PutAsJsonAsync(path, new { name = "  Edited Name  ", email = updated.ToUpperInvariant() });
        var body = await CustomerTestRequests.BodyAsync(response, HttpStatusCode.OK);
        await Assert.That(body.GetProperty("id").GetInt64()).IsEqualTo(id);
        await Assert.That(body.GetProperty("name").GetString()).IsEqualTo("Edited Name");
        await Assert.That(body.GetProperty("email").GetString()).IsEqualTo(updated);
        await Assert.That(body.TryGetProperty("photoReference", out _)).IsFalse();
        await Assert.That(await api.Database.CountCustomersAsync(original)).IsEqualTo(0);

        using var keep = await client.PutAsJsonAsync(path, new { name = "Same Email", email = updated.ToUpperInvariant() });
        body = await CustomerTestRequests.BodyAsync(keep, HttpStatusCode.OK);
        await Assert.That(body.GetProperty("name").GetString()).IsEqualTo("Same Email");
        await Assert.That(await StoredAsync(id)).IsEqualTo(("Same Email", updated, (string?)null));
        await Assert.That(await api.Database.NotificationsAsync(updated, "BIENVENIDA")).IsEmpty();
    }

    [Test]
    public async Task EditOnlyChangesTheIdInTheRoute()
    {
        using var client = api.CreateClient();
        var email = UniqueEmail.For("route.edit");
        var id = await CustomerTestRequests.CreateAsync(client, "Original", email);
        var otherEmail = UniqueEmail.For("body.edit");
        var other = await CustomerTestRequests.CreateAsync(client, "Untouched", otherEmail);

        using var edit = await client.PutAsJsonAsync($"/api/customers/{id}?id={other}",
            new { id = other, name = "Edited", email });
        var body = await CustomerTestRequests.BodyAsync(edit, HttpStatusCode.OK);
        await Assert.That(body.GetProperty("id").GetInt64()).IsEqualTo(id);
        await Assert.That(await StoredAsync(id)).IsEqualTo(("Edited", email, (string?)null));
        await Assert.That(await StoredAsync(other)).IsEqualTo(("Untouched", otherEmail, (string?)null));
    }

    [Test]
    public async Task EditRejectsDuplicateAndInvalidInputWithoutChangingTheRow()
    {
        using var client = api.CreateClient();
        var taken = UniqueEmail.For("edit.taken");
        var original = UniqueEmail.For("edit.owner");
        await CustomerTestRequests.CreateAsync(client, "Other", taken);
        var id = await CustomerTestRequests.CreateAsync(client, "Original", original);
        var path = $"/api/customers/{id}";
        using var duplicate = await client.PutAsJsonAsync(path, new { name = "Rejected", email = taken.ToUpperInvariant() });
        await CustomerTestRequests.ProblemAsync(duplicate, HttpStatusCode.Conflict, "conflict", path,
            $"El correo ya esta registrado: {taken}");

        using var invalid = await client.PutAsJsonAsync(path, new { name = " ", email = "no-es-correo" });
        var problem = await CustomerTestRequests.ProblemAsync(invalid, HttpStatusCode.BadRequest, "validation", path);
        await Assert.That(problem.GetProperty("errors").GetArrayLength()).IsEqualTo(2);
        await Assert.That(await StoredAsync(id)).IsEqualTo(("Original", original, (string?)null));

        const string invalidId = "/api/customers/-1";
        using var negative = await client.PutAsJsonAsync(invalidId, new { name = "Valid", email = original });
        problem = await CustomerTestRequests.ProblemAsync(negative, HttpStatusCode.BadRequest, "validation", invalidId);
        await Assert.That(problem.GetProperty("errors")[0].GetProperty("message").GetString())
            .IsEqualTo("El identificador debe ser positivo");

        const string missing = "/api/customers/9223372036854775807";
        using var notFound = await client.PutAsJsonAsync(missing, new { name = "Valid", email = original });
        await CustomerTestRequests.ProblemAsync(notFound, HttpStatusCode.NotFound, "not-found", missing, "Cliente no encontrado");
    }

    [Test]
    public async Task PhotoAcceptsExactlyTwoMiBAndPersistsReferenceAcrossEdit()
    {
        using var client = api.CreateClient();
        var email = UniqueEmail.For("photo");
        var id = await CustomerTestRequests.CreateAsync(client, "Photo Customer", email);
        using var response = await UploadAsync(client, id, "image/png", 2 * 1024 * 1024);
        var body = await CustomerTestRequests.BodyAsync(response, HttpStatusCode.OK);
        var reference = body.GetProperty("photoReference").GetString();
        await Assert.That(reference).StartsWith($"mock://customers/{id}/");
        await Assert.That(body.GetProperty("id").GetInt64()).IsEqualTo(id);
        await Assert.That(body.GetProperty("name").GetString()).IsEqualTo("Photo Customer");
        await Assert.That(body.GetProperty("email").GetString()).IsEqualTo(email);
        await Assert.That(await StoredAsync(id)).IsEqualTo(("Photo Customer", email, reference));

        using var edit = await client.PutAsJsonAsync($"/api/customers/{id}", new { name = "Edited", email });
        await CustomerTestRequests.BodyAsync(edit, HttpStatusCode.OK);
        await Assert.That(await StoredAsync(id)).IsEqualTo(("Edited", email, reference));
    }

    [Test]
    public async Task PhotoRejectsInvalidFilesWithoutChangingTheRow()
    {
        using var client = api.CreateClient();
        var email = UniqueEmail.For("photo.invalid");
        var id = await CustomerTestRequests.CreateAsync(client, "Original", email);
        var path = $"/api/customers/{id}/photo";

        using var empty = await UploadAsync(client, id, "image/jpeg", 0);
        await CustomerTestRequests.ProblemAsync(empty, HttpStatusCode.BadRequest, "invalid-input", path,
            "Imagen vacia o superior a 2 MB");
        using var unsupported = await UploadAsync(client, id, "text/plain", 1);
        await CustomerTestRequests.ProblemAsync(unsupported, HttpStatusCode.BadRequest, "invalid-input", path,
            "Solo se aceptan PNG y JPEG");
        using var oversized = await UploadAsync(client, id, "image/jpeg", 2 * 1024 * 1024 + 1);
        var problem = await CustomerTestRequests.BodyAsync(oversized, HttpStatusCode.RequestEntityTooLarge);
        await Assert.That(oversized.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo("Maximum upload size exceeded");
        await Assert.That(problem.GetProperty("instance").GetString()).IsEqualTo(path);
        await Assert.That(await StoredAsync(id)).IsEqualTo(("Original", email, (string?)null));
    }

    [Test]
    public async Task PhotoRejectsMissingCustomerAndMissingMultipartFile()
    {
        using var client = api.CreateClient();
        var email = UniqueEmail.For("photo.missing-part");
        var id = await CustomerTestRequests.CreateAsync(client, "Original", email);
        using var missing = await UploadAsync(client, long.MaxValue, "image/jpeg", 1);
        await CustomerTestRequests.ProblemAsync(missing, HttpStatusCode.NotFound, "not-found",
            $"/api/customers/{long.MaxValue}/photo", "Cliente no encontrado");

        var path = $"/api/customers/{id}/photo";
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent("not a file"), "file");
        using var missingFile = await client.PostAsync(path, form);
        var problem = await CustomerTestRequests.BodyAsync(missingFile, HttpStatusCode.BadRequest);
        await Assert.That(missingFile.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo("Required part 'file' is not present.");

        using var json = new ByteArrayContent("{}"u8.ToArray());
        json.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var wrongMedia = await client.PostAsync(path, json);
        problem = await CustomerTestRequests.BodyAsync(wrongMedia, HttpStatusCode.UnsupportedMediaType);
        await Assert.That(problem.GetProperty("detail").GetString())
            .IsEqualTo("Content-Type 'application/json' is not supported.");
        await Assert.That(await StoredAsync(id)).IsEqualTo(("Original", email, (string?)null));
    }

    [Test]
    public async Task EditAndPhotoRequireTellerEvenForTheCustomerWhoOwnsTheRecord()
    {
        using var client = api.CreateClient();
        var email = UniqueEmail.For("write.private");
        var id = await CustomerTestRequests.CreateAsync(client, "Original", email);
        var path = $"/api/customers/{id}";
        var photo = $"{path}/photo";
        foreach (var (token, status, problem) in new[]
        {
            (null, HttpStatusCode.Unauthorized, "unauthorized"),
            (TestTokens.Customer(id), HttpStatusCode.Forbidden, "forbidden"),
        })
        {
            client.DefaultRequestHeaders.Authorization = token;
            using var edit = await client.PutAsJsonAsync(path, new { name = "Rejected", email });
            await CustomerTestRequests.ProblemAsync(edit, status, problem, path);
            using var upload = await UploadAsync(client, id, "image/jpeg", 1);
            await CustomerTestRequests.ProblemAsync(upload, status, problem, photo);
        }

        await Assert.That(await StoredAsync(id)).IsEqualTo(("Original", email, (string?)null));
    }

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, long id, string mime, int size)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(new byte[size]);
        file.Headers.ContentType = new MediaTypeHeaderValue(mime);
        form.Add(file, "file", "photo");
        return await client.PostAsync($"/api/customers/{id}/photo", form);
    }

    private async Task<(string Name, string Email, string? Photo)> StoredAsync(long id)
    {
        await using var connection = new NpgsqlConnection(api.Database.ConnectionString);
        return await connection.QuerySingleAsync<(string, string, string?)>(
            "SELECT name, email, photo_reference FROM customers WHERE id = @id", new { id });
    }
}
