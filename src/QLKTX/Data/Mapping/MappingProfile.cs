using AutoMapper;
using QLKTX.Data.DTOs;
using QLKTX.Models.Entities;

namespace QLKTX.Data.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // RoomType
        CreateMap<RoomType, RoomTypeDto>()
            .ForMember(d => d.RoomCount, opt => opt.Ignore())
            .ForMember(d => d.OccupiedCount, opt => opt.Ignore());

        CreateMap<RoomTypeCreateDto, RoomType>();
        CreateMap<RoomTypeUpdateDto, RoomType>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
        CreateMap<RoomType, RoomTypeSelectDto>();

        // Room
        CreateMap<Room, RoomDto>()
            .ForMember(d => d.AreaName, opt => opt.MapFrom(s => s.Area.Name))
            .ForMember(d => d.RoomTypeName, opt => opt.MapFrom(s => s.RoomType.Name))
            .ForMember(d => d.CurrentOccupancy, opt => opt.MapFrom(s => s.CurrentOccupancy));

        CreateMap<RoomCreateDto, Room>();
        CreateMap<RoomUpdateDto, Room>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

        // Area
        CreateMap<Area, AreaDto>()
            .ForMember(d => d.ManagerName, opt => opt.MapFrom(s => s.Manager != null ? s.Manager.FullName : null))
            .ForMember(d => d.RoomCount, opt => opt.Ignore())
            .ForMember(d => d.OccupiedCount, opt => opt.Ignore());

        CreateMap<AreaCreateDto, Area>();
        CreateMap<AreaUpdateDto, Area>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

        // User
        CreateMap<User, UserDto>()
            .ForMember(d => d.RoleName, opt => opt.MapFrom(s => s.Role.Name));

        CreateMap<UserCreateDto, User>();
        CreateMap<UserUpdateDto, User>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
    }
}