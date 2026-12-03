using Microsoft.Extensions.DependencyInjection;
using QLKTX.Application.Billing.Payments;
using QLKTX.Application.Billing.Services;

namespace QLKTX.Application.Billing;

public static class BillingModule
{
    public static IServiceCollection AddBillingModule(this IServiceCollection services)
    {
        services.AddOptions<PaymentOptions>();
        services.AddScoped<IPaymentGateway, SandboxPaymentGateway>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddSingleton<InvoiceReceiptPdfGenerator>();
        return services;
    }
}
