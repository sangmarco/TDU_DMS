using Microsoft.Extensions.DependencyInjection;
using QLKTX.Application.Reporting.Services;

namespace QLKTX.Application.Reporting;

public static class ReportingModule
{
    public static IServiceCollection AddReportingModule(this IServiceCollection services)
    {
        services.AddScoped<IReportingService, ReportingService>();
        services.AddSingleton<ReportExportGenerator>();
        return services;
    }
}
