using ShipmentTracker.Application;
using ShipmentTracker.Infrastructure;
using ShipmentTracker.WebApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Skip migrations in test environment — WebFactory uses EnsureCreated instead
if (!app.Environment.IsEnvironment("Testing"))
{
    await InfrastructureServiceRegistration.ApplyMigrationsAsync(app.Services);
}

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();

public partial class Program { }