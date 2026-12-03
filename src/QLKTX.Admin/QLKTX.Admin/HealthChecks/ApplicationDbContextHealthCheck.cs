using Microsoft.Extensions.Diagnostics.HealthChecks;
using QLKTX.Infrastructure.Data;

namespace QLKTX.Admin.HealthChecks;

public sealed class ApplicationDbContextHealthCheck : IHealthCheck
{
    private readonly ApplicationDbContext _dbContext;

    public ApplicationDbContextHealthCheck(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database reachable")
                : HealthCheckResult.Unhealthy("Database unreachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database check failed", ex);
        }
    }
}
