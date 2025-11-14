using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PMO.Application.Interfaces;
using PMO.Infrastructure.Messaging;
using PMO.Infrastructure.Persistence;
using PMO.Infrastructure.Persistence.Repositories;
using PMO.Infrastructure.Services;
using StackExchange.Redis;

namespace PMO.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // PostgreSQL Database
        services.AddDbContext<PMODbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("PostgreSQL") ?? 
                "Host=localhost;Database=pmo_db;Username=pmo_user;Password=pmo_password",
                b => b.MigrationsAssembly(typeof(PMODbContext).Assembly.FullName)));

        // Redis Cache
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var connectionString = configuration.GetConnectionString("Redis") ?? "localhost:6379";
            return ConnectionMultiplexer.Connect(connectionString);
        });
        
        services.AddScoped<ICacheService, RedisCacheService>();
        services.AddMemoryCache();

        // MinIO Storage
        services.Configure<MinioOptions>(configuration.GetSection("Minio"));
        services.AddSingleton<IStorageService, MinioStorageService>();

        // RabbitMQ Messaging
        services.Configure<RabbitMQOptions>(configuration.GetSection("RabbitMQ"));
        services.AddSingleton<IMessageBus, RabbitMqMessageBus>();

        // Repositories
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Other services
        services.AddScoped<IAntivirusService, MockAntivirusService>();
        services.AddScoped<IHashService, HashService>();

        return services;
    }
}

// Configuration Options
public class MinioOptions
{
    public string Endpoint { get; set; } = "localhost:9000";
    public string AccessKey { get; set; } = "minioadmin";
    public string SecretKey { get; set; } = "minioadmin";
    public string BucketName { get; set; } = "pmo-documents";
    public bool UseSSL { get; set; } = false;
}

public class RabbitMQOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "pmo-events";
}