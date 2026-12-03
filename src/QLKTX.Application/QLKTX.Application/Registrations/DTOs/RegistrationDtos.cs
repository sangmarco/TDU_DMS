using System.ComponentModel.DataAnnotations;
using QLKTX.Application.Common.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Registrations.DTOs;

public class RegistrationPeriodDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime RegistrationOpen { get; set; }
    public DateTime RegistrationClose { get; set; }
    public bool IsActive { get; set; }
    public int RegistrationCount { get; set; }
    public bool IsOpen => IsActive && DateTime.UtcNow >= RegistrationOpen && DateTime.UtcNow <= RegistrationClose;
}

public class RegistrationPeriodRequest
{
    [Required(ErrorMessage = "Mã kỳ đăng ký không được để trống")]
    [MaxLength(20, ErrorMessage = "Mã kỳ tối đa 20 ký tự")]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Tên kỳ đăng ký không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên kỳ tối đa 200 ký tự")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Ngày bắt đầu không được để trống")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Ngày kết thúc không được để trống")]
    public DateTime EndDate { get; set; }

    [Required(ErrorMessage = "Thời điểm mở đăng ký không được để trống")]
    public DateTime RegistrationOpen { get; set; }

    [Required(ErrorMessage = "Thời điểm đóng đăng ký không được để trống")]
    public DateTime RegistrationClose { get; set; }

    public bool IsActive { get; set; } = true;
}

public class RegisterForRoomRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khu nhà mong muốn")]
    public int PreferredAreaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Khu nhà nguyện vọng 2 không hợp lệ")]
    public int? PreferredAreaId2 { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Loại phòng mong muốn không hợp lệ")]
    public int? PreferredRoomTypeId { get; set; }

    [Range(1, 50, ErrorMessage = "Tầng mong muốn phải từ 1 đến 50")]
    public int? PreferredFloor { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự")]
    public string? Notes { get; set; }
}

public class ReviewRegistrationRequest
{
    public bool Approve { get; set; }
    public string? RejectionReason { get; set; }
}

public class AssignRoomRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn phòng")]
    public int RoomId { get; set; }
}

public class RegistrationDto
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public string? StudentCode { get; set; }
    public string StudentEmail { get; set; } = null!;
    public string? StudentClassName { get; set; }
    public int RegistrationPeriodId { get; set; }
    public string PeriodCode { get; set; } = null!;
    public string PeriodName { get; set; } = null!;
    public int? PreferredAreaId { get; set; }
    public string? PreferredAreaName { get; set; }
    public int? PreferredAreaId2 { get; set; }
    public string? PreferredArea2Name { get; set; }
    public int? PreferredRoomTypeId { get; set; }
    public string? PreferredRoomTypeName { get; set; }
    public int? PreferredFloor { get; set; }
    public RegistrationStatus Status { get; set; }
    public string StatusName => Status.ToDisplayName();
    public int? AssignedRoomId { get; set; }
    public string? AssignedRoomNumber { get; set; }
    public string? AssignedRoomAreaName { get; set; }
    public int? ReviewedById { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RegistrationFilterRequest : PagedRequest
{
    public int? PeriodId { get; set; }
    public RegistrationStatus? Status { get; set; }
}
