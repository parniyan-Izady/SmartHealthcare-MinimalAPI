using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SmartHealthcare.Infrastructure.Persistence.DbContext;

namespace SmartHealthcare.Api.Extensions;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly ApplicationDbContext _dbContext;

    public DatabaseHealthCheck(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("SQL Server connection is healthy.")
                : HealthCheckResult.Unhealthy("Cannot connect to SQL Server.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SQL Server health check failed.", ex);
        }
    }
}

public static class HealthCheckExtensions
{
    public static IServiceCollection AddApiHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy("API process is running."))
            .AddCheck<DatabaseHealthCheck>("sqlserver", tags: ["ready"]);

        return services;
    }

    public static IEndpointRouteBuilder MapApiHealthChecks(this IEndpointRouteBuilder app)
    {
        var liveOptions = new HealthCheckOptions
        {
            Predicate = check => check.Tags.Count == 0,
            ResponseWriter = WriteHealthResponseAsync
        };

        var readyOptions = new HealthCheckOptions
        {
            ResponseWriter = WriteHealthResponseAsync
        };

        app.MapHealthChecks("/health/live", liveOptions)
            .AllowAnonymous()
            .DisableRateLimiting();

        app.MapHealthChecks("/health/ready", readyOptions)
            .AllowAnonymous()
            .DisableRateLimiting();

        app.MapHealthChecks("/health", readyOptions)
            .AllowAnonymous()
            .DisableRateLimiting();

        return app;
    }

    private static Task WriteHealthResponseAsync(HttpContext httpContext, HealthReport report)
    {
        httpContext.Response.ContentType = "application/json; charset=utf-8";

        var payload = new
        {
            status = report.Status.ToString(),
            service = "SmartHealthcare.Api",
            timestampUtc = DateTime.UtcNow,
            totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2),
                description = entry.Value.Description
            })
        };

        return httpContext.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
