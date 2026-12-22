namespace MenuMint.Middleware;

// An AJAX call cannot use an HTML error page, so it gets a small JSON answer.
// Normal page requests are re-thrown to the usual error page (/Home/Error).
public class AjaxExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AjaxExceptionMiddleware> _logger;

    public AjaxExceptionMiddleware(RequestDelegate next, ILogger<AjaxExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (IsAjax(context.Request) && !context.Response.HasStarted)
        {
            _logger.LogError(ex, "AJAX request {Path} failed (request {RequestId})",
                context.Request.Path.Value, context.TraceIdentifier);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            // No exception details are sent to the browser
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Something went wrong. Please try again.",
                requestId = context.TraceIdentifier
            });
        }
    }

    private static bool IsAjax(HttpRequest request) => request.Headers["X-Requested-With"] == "XMLHttpRequest";
}