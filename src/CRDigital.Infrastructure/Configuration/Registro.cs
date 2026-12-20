using CRDigital.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CRDigital.Infrastructure;

public static class Registro
{
    public static IServiceCollection AddConsultas(this IServiceCollection services, string? connectionString = null)
    {
        var config = new NpgsqlConnectionStringBuilder
        {
            Host = Environment.GetEnvironmentVariable("PGR_DB_HOST") ?? "localhost",
            Port = int.Parse(Environment.GetEnvironmentVariable("PGR_DB_PORT") ?? "55432"),
            Database = Environment.GetEnvironmentVariable("PGR_DB_NAME") ?? "pgr_teste",
            Username = Environment.GetEnvironmentVariable("PGR_DB_USER") ?? "pgr_dev",
            Password = Environment.GetEnvironmentVariable("PGR_DB_PASSWORD") ?? "pgr_dev_password",
            Timeout = 5
        };
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString ?? config.ConnectionString));
        return services.AddScoped<IConsultas, Consultas>();
    }
}
