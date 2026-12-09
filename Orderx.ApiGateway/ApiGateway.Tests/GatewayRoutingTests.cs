using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;

namespace ApiGateway.Tests;

public class GatewayRoutingTests
{
    [Theory]
    [InlineData("/api/fooditems")]
    [InlineData("/api/orders")]
    [InlineData("/api/auth/login")]
    public async Task Gateway_RoutesRequest_AndInjectsGatewayGuardHeader(string path)
    {
        string? capturedGuardHeader = null;
        string? capturedPath = null;

        await using var downstream = WebApplication.CreateBuilder().Build();
        downstream.Urls.Add("http://127.0.0.1:0");
        downstream.Map("{**catch-all}", (HttpContext ctx) =>
        {
            capturedGuardHeader = ctx.Request.Headers["Api-Gateway-Guard"].FirstOrDefault();
            capturedPath = ctx.Request.Path.Value;
            return Results.Ok(new { proxied = true });
        });
        await downstream.StartAsync();
        var downstreamUrl = downstream.Urls.First();

        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ReverseProxy:Clusters:fooditem-cluster:Destinations:d1:Address", downstreamUrl);
            builder.UseSetting("ReverseProxy:Clusters:order-cluster:Destinations:d1:Address", downstreamUrl);
            builder.UseSetting("ReverseProxy:Clusters:auth-cluster:Destinations:d1:Address", downstreamUrl);
        });

        var client = factory.CreateClient();
        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("true", capturedGuardHeader);
        Assert.Equal(path, capturedPath);

        await downstream.StopAsync();
    }

    [Fact]
    public async Task Gateway_OverwritesSpoofedGatewayGuardHeader_AndForwardsPostBody()
    {
        string? capturedGuardHeader = null;
        string? capturedBody = null;

        await using var downstream = WebApplication.CreateBuilder().Build();
        downstream.Urls.Add("http://127.0.0.1:0");
        downstream.MapPost("{**catch-all}", async (HttpContext ctx) =>
        {
            capturedGuardHeader = ctx.Request.Headers["Api-Gateway-Guard"].FirstOrDefault();
            using var reader = new StreamReader(ctx.Request.Body);
            capturedBody = await reader.ReadToEndAsync();
            return Results.Ok();
        });
        await downstream.StartAsync();
        var downstreamUrl = downstream.Urls.First();

        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ReverseProxy:Clusters:order-cluster:Destinations:d1:Address", downstreamUrl);
        });

        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = new StringContent("{\"foodItemId\":1}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Api-Gateway-Guard", "false");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("true", capturedGuardHeader);
        Assert.Equal("{\"foodItemId\":1}", capturedBody);

        await downstream.StopAsync();
    }
}
