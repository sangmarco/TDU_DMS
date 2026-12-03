using Microsoft.Extensions.DependencyInjection;
using QLKTX.Application.Notifications.Services;
using QLKTX.Application.Registrations.Services;

namespace QLKTX.Application.Registrations;

public static class RegistrationModule
{
    public static IServiceCollection AddRegistrationModule(this IServiceCollection services)
    {
        services.AddScoped<IRegistrationPeriodService, RegistrationPeriodService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
        services.AddScoped<INotificationPublisher, NullNotificationPublisher>();

        return services;
    }
}
