using Microsoft.AspNetCore.Http;
using SharedLibrary.Middleware;

namespace SharedLibrary.Tests;

public class GatewayGuardTests
{
    [Fact]
    public async Task InvokeAsync_MissingGatewayHeader_Returns503()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var nextCalled = false;

        var middleware = new GatewayGuard(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_WithGatewayHeader_CallsNext()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["Api-Gateway-Guard"] = "true";
        var nextCalled = false;

        var middleware = new GatewayGuard(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }
}
