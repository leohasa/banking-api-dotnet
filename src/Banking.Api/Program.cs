using Banking.Api.Database;
using Banking.Api.Errors;
using Banking.Api.Security;
using Banking.Customers;
using Banking.Identity;
using Banking.Notifications;
using Banking.Shared.Infrastructure;
using FastEndpoints;
using FastEndpoints.OpenApi;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(services.GetRequiredService<IConfiguration>())
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Instance ??= context.HttpContext.Request.Path);
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
builder.Services.AddBankingSecurity();

builder.Services.AddBankingPersistence();
builder.Services.AddCustomersModule();
builder.Services.AddIdentityModule();
builder.Services.AddNotificationsModule();

builder.Services.AddFastEndpoints(options => options.Assemblies = [CustomersModule.Assembly, IdentityModule.Assembly]);
builder.Services.OpenApiDocument();

var app = builder.Build();

// Like Flyway in the Java reference: the schema is brought up to date before serving requests.
DatabaseMigrator.Apply(app.Configuration.GetConnectionString(PersistenceServiceCollectionExtensions.ConnectionStringName)
    ?? throw new InvalidOperationException("Missing connection string 'Banking'."));

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.UseFastEndpoints(config =>
{
    config.Errors.ContentType = "application/problem+json";
    config.Errors.ProducesMetadataType = typeof(Microsoft.AspNetCore.Mvc.ProblemDetails);
    config.Errors.ResponseBuilder = ValidationProblems.Build;
});

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference().AllowAnonymous();
// Liveness has no checks; readiness includes the database (503 while PostgreSQL does not answer).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

app.Run();

public partial class Program;
