using Serilog.Context;

namespace Banking.Api.Tracing;

internal sealed class RequestTraceMiddleware(RequestDelegate next)
{
    private const string Header = "X-Trace-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var values = context.Request.Headers[Header];
        var supplied = values.Count == 1 ? values[0] : null;
        var traceId = IsSafe(supplied) ? supplied! : Guid.NewGuid().ToString("N");
        context.TraceIdentifier = traceId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[Header] = traceId;
            return Task.CompletedTask;
        });
        using var scope = LogContext.PushProperty("traceId", traceId);
        await next(context);
    }

    private static bool IsSafe(string? value) =>
        value is { Length: >= 1 and <= 64 } &&
        value.All(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-');
}
