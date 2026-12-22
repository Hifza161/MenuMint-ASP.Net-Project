using System.Diagnostics;

namespace MenuMint.Middleware;

// Gives every request an id (returned in X-Request-ID) and logs how long it took
public class RequestLoggingMiddleware
{
    private const int SlowMilliseconds = 1000;

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["X-Request-ID"] = context.TraceIdentifier;
        var timer = Stopwatch.StartNew();
        var failed = true;

        try
        {
            await _next(context);
            failed = false;
        }
        finally
        {
            timer.Stop();
            var status = failed ? StatusCodes.Status500InternalServerError : context.Response.StatusCode;
            var level = status >= 500 || timer.ElapsedMilliseconds > SlowMilliseconds
                ? LogLevel.Warning
                : LogLevel.Information;

            // Only the path is logged: query strings can hold personal data (e.g. an email address)
            _logger.Log(level, "{Method} {Path} responded {Status} in {Elapsed} ms (request {RequestId})",
                context.Request.Method, context.Request.Path.Value, status,
                timer.ElapsedMilliseconds, context.TraceIdentifier);
        }
    }
}