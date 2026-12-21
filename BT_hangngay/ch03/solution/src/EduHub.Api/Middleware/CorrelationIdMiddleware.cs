using Serilog.Context;

namespace EduHub.Api.Middleware;

/// <summary>
/// Gives every request a correlation id: reuse the one sent by the client (X-Correlation-Id) or create a new one,
/// echo it in the response, and attach it to every log event written while the request is handled.
/// </summary>
public class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private const int MaxLength = 64;

    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var id = ctx.Request.Headers[HeaderName].FirstOrDefault();
        // A client-supplied value ends up in log files, so accept only short, harmless values (no log injection).
        if (!IsSafe(id))
            id = Guid.NewGuid().ToString("N");

        ctx.Response.Headers[HeaderName] = id;   // give it back so the caller can quote it in a bug report
        using (LogContext.PushProperty("CorrelationId", id))
            await _next(ctx);                    // every log line written below this point carries the id
    }

    private static bool IsSafe(string? id)
        => !string.IsNullOrEmpty(id)
           && id.Length <= MaxLength
           && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
