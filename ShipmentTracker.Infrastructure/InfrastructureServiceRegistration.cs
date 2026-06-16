using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShipmentTracker.Application.Interfaces;
using ShipmentTracker.Domain.Interfaces;
using ShipmentTracker.Infrastructure.Persistence;
using ShipmentTracker.Infrastructure.Repositories;
using ShipmentTracker.Infrastructure.Services;

namespace ShipmentTracker.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=shipment_tracker.db";

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IShipmentEventRepository, ShipmentEventRepository>();
        services.AddScoped<IShipmentRepository, ShipmentRepository>();
        services.AddSingleton<IContentHashService, ContentHashService>();

        return services;
    }

    public static async Task ApplyMigrationsAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
}