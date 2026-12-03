using Microsoft.Extensions.DependencyInjection;
using QLKTX.Application.Maintenance.Services;

namespace QLKTX.Application.Maintenance;

public static class MaintenanceModule
{
    public static IServiceCollection AddMaintenanceModule(this IServiceCollection services)
    {
        services.AddScoped<IMaintenanceService, MaintenanceService>();
        return services;
    }
}
