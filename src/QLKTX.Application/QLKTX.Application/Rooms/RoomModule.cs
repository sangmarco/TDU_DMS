using Microsoft.Extensions.DependencyInjection;
using QLKTX.Application.Rooms.Services;

namespace QLKTX.Application.Rooms;

public static class RoomModule
{
    public static IServiceCollection AddRoomModule(this IServiceCollection services)
    {
        services.AddScoped<IAreaService, AreaService>();
        services.AddScoped<IRoomTypeService, RoomTypeService>();
        services.AddScoped<IRoomService, RoomService>();

        return services;
    }
}
