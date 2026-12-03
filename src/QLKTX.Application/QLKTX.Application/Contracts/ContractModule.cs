using Microsoft.Extensions.DependencyInjection;
using QLKTX.Application.Contracts.Services;

namespace QLKTX.Application.Contracts;

public static class ContractModule
{
    public static IServiceCollection AddContractModule(this IServiceCollection services)
    {
        services.AddScoped<IContractService, ContractService>();
        return services;
    }
}
