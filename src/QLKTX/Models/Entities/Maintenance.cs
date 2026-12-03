namespace QLKTX.Models.Entities;

public class MaintenanceRequest : BaseEntity
{
    public string RequestCode { get; set; } = null!;    // REQ-2024-0001
    public int StudentId { get; set; }
    public int RoomId { get; set; }
    public string Title { get; set; } = null!;          // "Điều hòa không mát", "Vòi nước rò rỉ"
    public string? Description { get; set; }
    public MaintenancePriority Priority { get; set; } = MaintenancePriority.Normal;
    public string Category { get; set; } = null!;       // Electrical, Plumbing, Furniture, Internet, AC, Other
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Submitted;
    public int? AssignedTo { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? RejectionReason { get; set; }
    public byte? StudentRating { get; set; }            // 1-5 sao
    public string? StudentFeedback { get; set; }

    // Navigation
    public virtual User Student { get; set; } = null!;
    public virtual Room Room { get; set; } = null!;
    public virtual User? Assignee { get; set; }
    public virtual ICollection<MaintenanceUpdate> Updates { get; set; } = new List<MaintenanceUpdate>();
}

public class MaintenanceUpdate : BaseEntity
{
    public int RequestId { get; set; }
    public int UpdatedBy { get; set; }
    public MaintenanceStatus Status { get; set; }
    public string? Description { get; set; }
    public string? ImageUrls { get; set; }              // JSON array URLs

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
    Submitted = 1,        // Đã gửi
    Assigned = 2,         // Đã phân công
    InProgress = 3,       // Đang xử lý
    WaitingParts = 4,     // Chờ vật tư
    Completed = 5,        // Hoàn thành
    Cancelled = 6,        // Hủy
    Rejected = 7          // Từ chối
}