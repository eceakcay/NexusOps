using Serilog.Context;

namespace NexusOps.API.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName =
        "X-Correlation-ID";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(
        RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context)
    {
        var suppliedId =
            context.Request.Headers[HeaderName]
                .ToString();

        var correlationId =
            IsValidCorrelationId(suppliedId)
                ? suppliedId
                : Guid.NewGuid().ToString("N");

        context.Items["CorrelationId"] =
            correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] =
                correlationId;

            return Task.CompletedTask;
        });

        using (LogContext.PushProperty(
            "CorrelationId",
            correlationId))
        {
            await _next(context);
        }
    }

    private static bool IsValidCorrelationId(
        string value)
    {
        return !string.IsNullOrWhiteSpace(value)
            && value.Length <= 64
            && value.All(character =>
                char.IsAsciiLetterOrDigit(character)
                || character == '-'
                || character == '_');
    }
}
