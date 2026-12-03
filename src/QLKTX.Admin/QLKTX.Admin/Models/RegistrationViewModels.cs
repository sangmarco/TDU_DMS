using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Application.Rooms.DTOs;

namespace QLKTX.Admin.Models;

public class RegistrationListViewModel
{
    public PagedResult<RegistrationDto> Registrations { get; set; } = new();
    public RegistrationFilterRequest Filter { get; set; } = new();
    public IReadOnlyList<RegistrationPeriodDto> Periods { get; set; } = new List<RegistrationPeriodDto>();
    public IReadOnlyList<RoomDto> AvailableRooms { get; set; } = new List<RoomDto>();
}

public class RegistrationPeriodListViewModel
{
    public PagedResult<RegistrationPeriodDto> Periods { get; set; } = new();
    public string? Search { get; set; }
}
