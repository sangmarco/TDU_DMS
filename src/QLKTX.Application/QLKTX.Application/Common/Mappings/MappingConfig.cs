using Mapster;
using QLKTX.Core.Entities;
using QLKTX.Application.Auth.DTOs;

namespace QLKTX.Application.Common.Mappings;

public static class MappingConfig
{
    public static void Configure()
    {
        TypeAdapterConfig<User, UserDto>.NewConfig()
            .Map(dest => dest.RoleName, src => src.Role.Name);

        TypeAdapterConfig<RegisterRequest, User>.NewConfig()
            .Map(dest => dest.PasswordHash, src => src.Password);
    }
}