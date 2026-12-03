using FluentValidation;
using Mapster;
using Microsoft.Extensions.DependencyInjection;
using QLKTX.Application.Auth.DTOs;
using QLKTX.Application.Auth.Services;
using QLKTX.Application.Auth.Validators;
using QLKTX.Application.Common.Mappings;
using QLKTX.Application.Common.Behaviors;
using MediatR;

namespace QLKTX.Application.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services)
    {
        // Validators
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RegisterRequest>, RegisterRequestValidator>();
        services.AddScoped<IValidator<ForgotPasswordRequest>, ForgotPasswordRequestValidator>();
        services.AddScoped<IValidator<ResetPasswordRequest>, ResetPasswordRequestValidator>();
        services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();

        // Services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<AdminAccountSeeder>();

        // Mapster
        MappingConfig.Configure();

        return services;
    }
}