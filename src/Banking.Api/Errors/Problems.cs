using Microsoft.AspNetCore.Mvc;

namespace Banking.Api.Errors;

/// <summary>Problem Details (RFC 9457) with the same type URIs and titles as the Java reference.</summary>
internal static class Problems
{
    private const string TypeBase = "https://banking.example/problems/";

    public static ProblemDetails Of(int status, string type, string title, string detail) => new()
    {
        Status = status,
        Type = TypeBase + type,
        Title = title,
        Detail = detail,
    };

    public static async Task WriteAsync(HttpContext http, ProblemDetails problem)
    {
        http.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        var writer = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await writer.WriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem });
    }
}
