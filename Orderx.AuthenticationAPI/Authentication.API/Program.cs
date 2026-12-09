using Authentication.API.Data;
using Authentication.API.Repositories;
using SharedLibrary.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

SharedServiceContainer.AddSharedServices<AuthDbContext>(
    builder.Services,
    builder.Configuration,
    builder.Configuration["MySerilog:FileName"] ?? "AuthenticationAPI");

builder.Services.AddScoped<IUserRepository, UserRepository>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

SharedServiceContainer.UseSharedServices(app);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
