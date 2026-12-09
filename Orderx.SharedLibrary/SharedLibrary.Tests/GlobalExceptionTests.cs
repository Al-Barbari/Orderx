using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedLibrary.Middleware;
using System.Text.Json;

namespace SharedLibrary.Tests;

public class GlobalExceptionTests
{
    [Fact]
    public async Task InvokeAsync_SuccessfulRequest_DoesNotOverwriteResponse()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalException(async ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status200OK;
            await ctx.Response.WriteAsync("OK");
        });

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal("OK", body);
    }

    [Fact]
    public async Task InvokeAsync_UnhandledException_Returns500ProblemDetails()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalException(_ => throw new InvalidOperationException("Boom"));

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var problem = JsonSerializer.Deserialize<ProblemDetails>(body);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal(500, problem!.Status);
    }

    [Theory]
    [InlineData(typeof(TimeoutException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task InvokeAsync_TimeoutOrCanceledException_Returns408ProblemDetails(Type exceptionType)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Timed out")!;

        var middleware = new GlobalException(_ => throw exception);

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var problem = JsonSerializer.Deserialize<ProblemDetails>(body);

        Assert.Equal(StatusCodes.Status408RequestTimeout, context.Response.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal(408, problem!.Status);
        Assert.Equal("Timeout", problem.Title);
    }

    [Theory]
    [InlineData(StatusCodes.Status401Unauthorized, "Alert")]
    [InlineData(StatusCodes.Status403Forbidden, "Out Of Access")]
    [InlineData(StatusCodes.Status429TooManyRequests, "Warning")]
    public async Task InvokeAsync_ErrorStatusCodes_ReturnsProblemDetails(int statusCode, string expectedTitle)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalException(ctx =>
        {
            ctx.Response.StatusCode = statusCode;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var problem = JsonSerializer.Deserialize<ProblemDetails>(body);

        Assert.NotNull(problem);
        Assert.Equal(statusCode, problem!.Status);
        Assert.Equal(expectedTitle, problem.Title);
    }
}
