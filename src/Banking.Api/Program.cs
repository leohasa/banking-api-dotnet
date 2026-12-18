using Banking.Accounts;
using Banking.Api.Database;
using Banking.Api.Errors;
using Banking.Api.Security;
using Banking.Api.Tracing;
using Banking.Composition;
using Banking.Customers;
using Banking.Identity;
using Banking.Notifications;
using Banking.Shared.Infrastructure;
using FastEndpoints;
using FastEndpoints.OpenApi;
using FluentValidation.Results;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, logger) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    logger.ReadFrom.Configuration(configuration).ReadFrom.Services(services).Enrich.FromLogContext();
    if (!configuration.GetSection("Serilog:WriteTo").Exists())
    {
        logger.WriteTo.Console(outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] [{traceId}] {SourceContext}: {Message:lj}{NewLine}{Exception}");
    }
});

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddBankingSecurity();

builder.Services.AddBankingPersistence();
builder.Services.AddCustomersModule();
builder.Services.AddAccountsModule();
builder.Services.AddIdentityModule();
builder.Services.AddNotificationsModule();
builder.Services.AddComposition();

builder.Services.AddFastEndpoints(options =>
    options.Assemblies =
    [
        CustomersModule.Assembly,
        AccountsModule.Assembly,
        IdentityModule.Assembly,
        CompositionModule.Assembly,
    ]);
builder.Services.OpenApiDocument();

var app = builder.Build();

// Like Flyway in the Java reference: the schema is brought up to date before serving requests.
DatabaseMigrator.Apply(
    app.Configuration.GetConnectionString(PersistenceServiceCollectionExtensions.ConnectionStringName)
        ?? throw new InvalidOperationException("Missing connection string 'Banking'."),
    app.Configuration.GetValue<bool>("DemoData:Enabled"),
    app.Logger);

app.UseMiddleware<RequestTraceMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.UseFastEndpoints(config =>
{
    config.Errors.ContentType = "application/problem+json";
    config.Errors.ProducesMetadataType = typeof(ProblemDetails);
    config.Errors.ResponseBuilder = BuildValidationProblem;
});

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference().AllowAnonymous();
app.MapGet("/api/status", () => new { status = "ok", service = "banking-api" }).AllowAnonymous();
// Liveness has no checks; readiness includes the database (503 while PostgreSQL does not answer).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

app.Run();

static object BuildValidationProblem(List<ValidationFailure> failures, HttpContext http, int statusCode)
{
    if (http.GetEndpoint()?.Metadata.GetMetadata<EndpointDefinition>()?.EndpointType.Assembly != AccountsModule.Assembly)
        return ValidationProblems.Build(failures, http, statusCode);

    var failure = failures.FirstOrDefault(f =>
        f.ErrorCode is "malformed-body" or "invalid-parameter" or "missing-parameter");
    // Body binding failures lack a FluentValidation rule code.
    var code = failure?.ErrorCode;
    if (code is null && HttpMethods.IsPost(http.Request.Method) && failures.Any(f => string.IsNullOrEmpty(f.ErrorCode)))
        code = "malformed-body";

    var problem = code switch
    {
        "malformed-body" => Problems.Of(400, "malformed-body", "Cuerpo de la petición inválido",
            "El cuerpo no es un JSON válido o contiene valores no permitidos"),
        "invalid-parameter" => Problems.Of(400, "invalid-parameter", "Parámetro inválido", failure!.ErrorMessage),
        "missing-parameter" => new ProblemDetails
        {
            Status = 400, Type = "about:blank", Title = "Bad Request", Detail = failure!.ErrorMessage,
        },
        _ => (ProblemDetails)ValidationProblems.Build(failures, http, statusCode),
    };
    if (failure is null && HttpMethods.IsGet(http.Request.Method))
        problem.Detail = "La petición tiene parámetros inválidos";
    problem.Instance ??= http.Request.Path;
    problem.Extensions.TryAdd("traceId", http.TraceIdentifier);
    return problem;
}

public partial class Program;
