using Banking.Shared.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Banking.Api.Errors;

/// <summary>Single error translator: exception type -> HTTP status and Problem Details.</summary>
internal sealed class ProblemDetailsExceptionHandler(ILogger<ProblemDetailsExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            NotFoundException e => Problems.Of(404, "not-found", "Recurso no encontrado", e.Message),
            ConflictException e => Problems.Of(409, "conflict", "Conflicto con el estado actual", e.Message),
            BusinessRuleException e => Problems.Of(422, "business-rule", "Regla de negocio incumplida", e.Message),
            InvalidInputException e => Problems.Of(400, "invalid-input", "Entrada inválida", e.Message),
            UnauthorizedException e => Problems.Of(401, "unauthorized", "No autenticado", e.Message),
            // A database constraint not translated before: 409 without the SQL message.
            DbUpdateException => Problems.Of(409, "conflict", "Conflicto con el estado actual",
                "Los datos enviados chocan con datos ya registrados"),
            _ => Problems.Of(500, "internal-error", "Error interno", "Ocurrió un error inesperado"),
        };

        if (problem.Status == 500)
        {
            logger.LogError(exception, "Unhandled error");
        }
        else if (exception is DbUpdateException)
        {
            logger.LogWarning(exception, "Data integrity violation");
        }

        await Problems.WriteAsync(http, problem);
        return true;
    }
}
