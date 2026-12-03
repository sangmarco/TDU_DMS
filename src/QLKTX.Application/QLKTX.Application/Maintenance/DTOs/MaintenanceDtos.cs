using System.ComponentModel.DataAnnotations;
using QLKTX.Application.Common.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Maintenance.DTOs;

public class MaintenanceRequestDto
{
    public int Id { get; set; }
    public string RequestCode { get; set; } = null!;
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public string? StudentCode { get; set; }
    public string? StudentClassName { get; set; }
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = null!;
    public string? AreaName { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public MaintenancePriority Priority { get; set; }
    public string PriorityName => Priority.ToDisplayName();
    public string Category { get; set; } = null!;
    public MaintenanceStatus Status { get; set; }
    public string StatusName => Status.ToDisplayName();
    public int? AssignedTo { get; set; }
    public string? AssigneeName { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? RejectionReason { get; set; }
    public byte? StudentRating { get; set; }
    public string? StudentFeedback { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool CanRate => Status == MaintenanceStatus.Completed && StudentRating == null;
    public IReadOnlyList<MaintenanceUpdateDto> Updates { get; set; } = new List<MaintenanceUpdateDto>();
}

public class MaintenanceUpdateDto
{
    public int Id { get; set; }
    public MaintenanceStatus Status { get; set; }
    public string StatusName => Status.ToDisplayName();
    public string? Description { get; set; }
    public string? ImageUrls { get; set; }
    public string? UpdaterName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateMaintenanceRequest
{
    public int? RoomId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề sự cố")]
    [MaxLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự")]
    public string Title { get; set; } = null!;

    [MaxLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự")]
    public string? Description { get; set; }

    [Range(1, 4, ErrorMessage = "Mức độ ưu tiên không hợp lệ")]
    public int Priority { get; set; } = (int)MaintenancePriority.Normal;

    [Required(ErrorMessage = "Vui lòng chọn loại sự cố")]
    [MaxLength(50, ErrorMessage = "Loại sự cố tối đa 50 ký tự")]
    public string Category { get; set; } = null!;

    [MaxLength(1000, ErrorMessage = "Danh sách ảnh tối đa 1000 ký tự")]
    public string? ImageUrls { get; set; }
}

public class AssignMaintenanceRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn nhân viên xử lý")]
    public int AssignedTo { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Chi phí dự kiến không hợp lệ")]
    public decimal? EstimatedCost { get; set; }
}

public class UpdateMaintenanceRequest
{
    [Range(3, 4, ErrorMessage = "Trạng thái xử lý không hợp lệ")]
    public int Status { get; set; }

    [MaxLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự")]
    public string? Description { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Chi phí dự kiến không hợp lệ")]
    public decimal? EstimatedCost { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Chi phí thực tế không hợp lệ")]
    public decimal? ActualCost { get; set; }

    [MaxLength(1000, ErrorMessage = "Danh sách ảnh tối đa 1000 ký tự")]
    public string? ImageUrls { get; set; }
}

public class CompleteMaintenanceRequest
{
    [Range(0, 1_000_000_000, ErrorMessage = "Chi phí thực tế không hợp lệ")]
    public decimal? ActualCost { get; set; }

    [MaxLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự")]
    public string? Description { get; set; }

    [MaxLength(1000, ErrorMessage = "Danh sách ảnh tối đa 1000 ký tự")]
    public string? ImageUrls { get; set; }
}

public class RejectMaintenanceRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do từ chối")]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string Reason { get; set; } = null!;
}

public class RateMaintenanceRequest
{
    [Range(1, 5, ErrorMessage = "Đánh giá từ 1 đến 5 sao")]
    public byte Rating { get; set; }

    [MaxLength(500, ErrorMessage = "Phản hồi tối đa 500 ký tự")]
    public string? Feedback { get; set; }
}

public class MaintenanceFilterRequest : PagedRequest
{
    public MaintenanceStatus? Status { get; set; }
    public MaintenancePriority? Priority { get; set; }
    public int? StudentId { get; set; }
    public int? RoomId { get; set; }
    public int? AssignedTo { get; set; }
    public string? Category { get; set; }
}
