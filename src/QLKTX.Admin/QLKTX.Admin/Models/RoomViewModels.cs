using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Rooms.DTOs;

namespace QLKTX.Admin.Models;

public class RoomListViewModel
{
    public PagedResult<RoomDto> Rooms { get; set; } = new();
    public RoomFilterRequest Filter { get; set; } = new();
    public IReadOnlyList<AreaDto> Areas { get; set; } = new List<AreaDto>();
    public IReadOnlyList<RoomTypeDto> RoomTypes { get; set; } = new List<RoomTypeDto>();
}

public class RoomFormViewModel
{
    public int? Id { get; set; }
    public RoomRequest Room { get; set; } = new();
    public IReadOnlyList<AreaDto> Areas { get; set; } = new List<AreaDto>();
    public IReadOnlyList<RoomTypeDto> RoomTypes { get; set; } = new List<RoomTypeDto>();
}

public class AreaListViewModel
{
    public PagedResult<AreaDto> Areas { get; set; } = new();
    public string? Search { get; set; }
}

public class RoomTypeListViewModel
{
    public PagedResult<RoomTypeDto> RoomTypes { get; set; } = new();
    public string? Search { get; set; }
}
