using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class MaintenanceRequest : BaseEntity
{
    public string RequestCode { get; set; } = null!;
    public int StudentId { get; set; }
    public int RoomId { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public MaintenancePriority Priority { get; set; } = MaintenancePriority.Normal;
    public string Category { get; set; } = null!;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Submitted;
    public int? AssignedTo { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? RejectionReason { get; set; }
    public byte? StudentRating { get; set; }
    public string? StudentFeedback { get; set; }

    public virtual User Student { get; set; } = null!;
    public virtual Room Room { get; set; } = null!;
    public virtual User? Assignee { get; set; }
    public virtual ICollection<MaintenanceUpdate> Updates { get; set; } = new List<MaintenanceUpdate>();
}

public class MaintenanceUpdate : BaseEntity
{
    public int RequestId { get; set; }
    public MaintenanceStatus Status { get; set; }
    public string? Description { get; set; }
    public string? ImageUrls { get; set; }
    public int UpdaterId { get; set; }

    public virtual MaintenanceRequest Request { get; set; } = null!;
    public virtual User Updater { get; set; } = null!;
}

public enum MaintenancePriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4
}

public enum MaintenanceStatus
{
    Submitted = 1,
    Assigned = 2,
    InProgress = 3,
    WaitingParts = 4,
    Completed = 5,
    Cancelled = 6,
    Rejected = 7
}

public static class MaintenancePriorityExtensions
{
    public static string ToDisplayName(this MaintenancePriority priority) => priority switch
    {
        MaintenancePriority.Low => "Thấp",
        MaintenancePriority.Normal => "Bình thường",
        MaintenancePriority.High => "Cao",
        MaintenancePriority.Urgent => "Khẩn cấp",
        _ => "Không xác định"
    };
}

public static class MaintenanceStatusExtensions
{
    public static string ToDisplayName(this MaintenanceStatus status) => status switch
    {
        MaintenanceStatus.Submitted => "Đã gửi",
        MaintenanceStatus.Assigned => "Đã phân công",
        MaintenanceStatus.InProgress => "Đang xử lý",
        MaintenanceStatus.WaitingParts => "Chờ vật tư",
        MaintenanceStatus.Completed => "Hoàn thành",
        MaintenanceStatus.Cancelled => "Đã hủy",
        MaintenanceStatus.Rejected => "Từ chối",
        _ => "Không xác định"
    };

    public static bool IsTerminal(this MaintenanceStatus status)
        => status is MaintenanceStatus.Completed or MaintenanceStatus.Cancelled or MaintenanceStatus.Rejected;

    public static bool CanTransitionTo(this MaintenanceStatus status, MaintenanceStatus target) => status switch
    {
        MaintenanceStatus.Submitted => target is MaintenanceStatus.Assigned or MaintenanceStatus.Rejected or MaintenanceStatus.Cancelled,
        MaintenanceStatus.Assigned => target is MaintenanceStatus.InProgress or MaintenanceStatus.Assigned or MaintenanceStatus.Rejected or MaintenanceStatus.Cancelled,
        MaintenanceStatus.InProgress => target is MaintenanceStatus.WaitingParts or MaintenanceStatus.Completed,
        MaintenanceStatus.WaitingParts => target is MaintenanceStatus.InProgress or MaintenanceStatus.Completed,
        _ => false
    };
}