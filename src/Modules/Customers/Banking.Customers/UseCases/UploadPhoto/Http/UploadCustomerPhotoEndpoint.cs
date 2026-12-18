using System.Net.Http.Headers;
using Banking.Customers.UseCases.UploadPhoto.Core;
using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Riok.Mapperly.Abstractions;

namespace Banking.Customers.UseCases.UploadPhoto.Http;

internal sealed class UploadCustomerPhotoEndpoint(UploadCustomerPhotoUseCase useCase)
    : Endpoint<UploadCustomerPhotoEndpoint.UploadCustomerPhotoRequest, UploadCustomerPhotoEndpoint.UploadCustomerPhotoResponse>
{
    private const long MaxRequestBytes = 3L * 1024 * 1024;

    public override void Configure()
    {
        Post("/api/customers/{id}/photo");
        Roles("TELLER");
        AllowFileUploads(dontAutoBindFormData: true);
        // Negotiate the request media type after authorization and include the reference error detail.
        Options(builder => builder.ClearDefaultAccepts());
        MaxRequestBodySize(MaxRequestBytes);
    }

    public override async Task HandleAsync(UploadCustomerPhotoRequest request, CancellationToken ct)
    {
        var httpRequest = HttpContext.Request;
        if (!MediaTypeHeaderValue.TryParse(httpRequest.ContentType, out var contentType) ||
            !string.Equals(contentType.MediaType, "multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            var detail = contentType is null
                ? "Could not parse Content-Type."
                : $"Content-Type '{contentType}' is not supported.";
            await Send.ResultAsync(Results.Problem(statusCode: StatusCodes.Status415UnsupportedMediaType,
                type: "about:blank", detail: detail));
            return;
        }

        if (httpRequest.ContentLength > MaxRequestBytes)
        {
            await SendSizeProblemAsync();
            return;
        }

        var form = await httpRequest.ReadFormAsync(ct);
        var file = form.Files.GetFile("file");
        if (form.Files.Any(part => part.Length > UploadCustomerPhotoUseCase.MaxFileBytes))
        {
            await SendSizeProblemAsync();
            return;
        }

        if (file is null)
        {
            await Send.ResultAsync(Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                type: "about:blank", detail: "Required part 'file' is not present."));
            return;
        }

        var result = await useCase.ExecuteAsync(UploadCustomerPhotoWebMapper.ToCommand(request, file), ct);
        await Send.ResponseAsync(UploadCustomerPhotoWebMapper.ToResponse(result), cancellation: ct);
    }

    private Task SendSizeProblemAsync() =>
        Send.ResultAsync(Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge,
            type: "about:blank", title: "Content Too Large", detail: "Maximum upload size exceeded"));

    internal sealed record UploadCustomerPhotoRequest([property: RouteParam] long Id);
    internal sealed record UploadCustomerPhotoResponse(long Id, string Name, string Email, string PhotoReference);
}

[Mapper]
internal static partial class UploadCustomerPhotoWebMapper
{
    public static UploadCustomerPhotoCommand ToCommand(UploadCustomerPhotoEndpoint.UploadCustomerPhotoRequest request, IFormFile file) =>
        new(request.Id, file.ContentType, file.Length);

    public static partial UploadCustomerPhotoEndpoint.UploadCustomerPhotoResponse ToResponse(UploadCustomerPhotoResult result);
}
