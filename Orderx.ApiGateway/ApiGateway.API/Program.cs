using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddTransforms(transformBuilderContext =>
    {
        transformBuilderContext.AddRequestTransform(transformContext =>
        {
            transformContext.ProxyRequest.Headers.Remove("Api-Gateway-Guard");
            transformContext.ProxyRequest.Headers.Add("Api-Gateway-Guard", "true");
            return ValueTask.CompletedTask;
        });
    });

var app = builder.Build();

app.MapReverseProxy();

app.Run();

public partial class Program { }
