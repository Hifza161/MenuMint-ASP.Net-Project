using MenuMint.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace MenuMint.Tests;

public class MiddlewareTests
{
    [Fact]
    public async Task SecurityHeaders_AreAdded()
    {
        var context = new DefaultHttpContext();

        await new SecurityHeadersMiddleware(_ => Task.CompletedTask).InvokeAsync(context);

        Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"].ToString());
        Assert.Equal("SAMEORIGIN", context.Response.Headers["X-Frame-Options"].ToString());
    }

    [Fact]
    public async Task RequestLogging_ReturnsTheRequestIdAndCallsNext()
    {
        var context = new DefaultHttpContext();
        var called = false;
        var middleware = new RequestLoggingMiddleware(
            _ => { called = true; return Task.CompletedTask; }, NullLogger<RequestLoggingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.True(called);
        Assert.Equal(context.TraceIdentifier, context.Response.Headers["X-Request-ID"].ToString());
    }

    private static AjaxExceptionMiddleware Failing() => new(
        _ => throw new InvalidOperationException("secret detail"),
        NullLogger<AjaxExceptionMiddleware>.Instance);

    [Fact]
    public async Task AjaxError_BecomesJsonWithoutDetails()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        context.Response.Body = new MemoryStream();

        await Failing().InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Equal(500, context.Response.StatusCode);
        Assert.DoesNotContain("secret detail", body);
    }

    [Fact]
    public async Task NormalRequestError_IsPassedOnToTheErrorPage() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => Failing().InvokeAsync(new DefaultHttpContext()));
}