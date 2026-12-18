using System.Diagnostics;
using System.Text.Json;
using FluentValidation.Results;

namespace Banking.Api.Errors;

/// <summary>FastEndpoints validation failures as Problem Details with an "errors" list (field and message).</summary>
internal static class ValidationProblems
{
    public static object Build(List<ValidationFailure> failures, HttpContext http, int statusCode)
    {
        var problem = Problems.Of(statusCode, "validation", "Datos de entrada inválidos",
            "La petición tiene campos inválidos");
        problem.Instance = http.Request.Path;
        problem.Extensions["errors"] = failures
            .Select(f => new { field = JsonNamingPolicy.CamelCase.ConvertName(f.PropertyName), message = f.ErrorMessage })
            .ToList();
        problem.Extensions["traceId"] = Activity.Current?.Id ?? http.TraceIdentifier;
        return problem;
    }
}
