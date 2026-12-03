using System.ComponentModel.DataAnnotations;
using QLKTX.Application.Common.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Rooms.DTOs;

public class AreaDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int? ManagerId { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public int RoomCount { get; set; }
}

public class AreaRequest
{
    [Required(ErrorMessage = "Mã khu nhà không được để trống")]
    [MaxLength(20, ErrorMessage = "Mã khu nhà tối đa 20 ký tự")]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Tên khu nhà không được để trống")]
    [MaxLength(100, ErrorMessage = "Tên khu nhà tối đa 100 ký tự")]
    public string Name { get; set; } = null!;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, 999, ErrorMessage = "Thứ tự hiển thị phải từ 0 đến 999")]
    public int SortOrder { get; set; }
}

public class RoomTypeDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int RoomCount { get; set; }
}

public class RoomTypeRequest
{
    [Required(ErrorMessage = "Mã loại phòng không được để trống")]
    [MaxLength(20, ErrorMessage = "Mã loại phòng tối đa 20 ký tự")]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Tên loại phòng không được để trống")]
    [MaxLength(100, ErrorMessage = "Tên loại phòng tối đa 100 ký tự")]
    public string Name { get; set; } = null!;

    [Range(1, 50, ErrorMessage = "Sức chứa phải từ 1 đến 50")]
    public int Capacity { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Giá cơ bản không hợp lệ")]
    public decimal BasePrice { get; set; }

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class RoomDto
{
    public int Id { get; set; }
    public int AreaId { get; set; }
    public string AreaCode { get; set; } = null!;
    public string AreaName { get; set; } = null!;
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = null!;
    public string RoomNumber { get; set; } = null!;
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public int CurrentOccupancy { get; set; }
    public int AvailableSlots => Math.Max(0, Capacity - CurrentOccupancy);
    public RoomStatus Status { get; set; }
    public string StatusName => Status.ToDisplayName();
    public decimal? PricePerMonth { get; set; }
    public string? Description { get; set; }
}

public class RoomRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khu nhà")]
    public int AreaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn loại phòng")]
    public int RoomTypeId { get; set; }

    [Required(ErrorMessage = "Số phòng không được để trống")]
    [MaxLength(20, ErrorMessage = "Số phòng tối đa 20 ký tự")]
    public string RoomNumber { get; set; } = null!;

    [Range(1, 50, ErrorMessage = "Tầng phải từ 1 đến 50")]
    public int Floor { get; set; }

    [Range(1, 50, ErrorMessage = "Sức chứa phải từ 1 đến 50")]
    public int? Capacity { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Giá thuê không hợp lệ")]
    public decimal? PricePerMonth { get; set; }

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    public string? Description { get; set; }
}

public class ChangeRoomStatusRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public RoomStatus? Status { get; set; }
}

public class RoomFilterRequest : PagedRequest
{
    public int? AreaId { get; set; }
    public int? RoomTypeId { get; set; }
    public RoomStatus? Status { get; set; }
}

public class OccupancySummaryDto
{
    public int TotalRooms { get; set; }
    public int Available { get; set; }
    public int Occupied { get; set; }
    public int Maintenance { get; set; }
    public int Locked { get; set; }
    public int TotalCapacity { get; set; }
    public int TotalOccupancy { get; set; }
    public double OccupancyRate => TotalCapacity == 0 ? 0 : Math.Round(TotalOccupancy * 100.0 / TotalCapacity, 1);
}
