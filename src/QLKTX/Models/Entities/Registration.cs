namespace QLKTX.Models.Entities;

public class Registration : BaseEntity
{
    public int StudentId { get; set; }
    public int RegistrationPeriodId { get; set; }
    public int? PreferredAreaId { get; set; }
    public int? PreferredAreaId2 { get; set; }
    public int? PreferredRoomTypeId { get; set; }
    public int? PreferredFloor { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;
    public int? AssignedRoomId { get; set; }
    public int? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public string? Notes { get; set; }

    // Navigation
    public virtual User Student { get; set; } = null!;
    public virtual RegistrationPeriod RegistrationPeriod { get; set; } = null!;
    public virtual Area? PreferredArea { get; set; }
    public virtual Area? PreferredArea2 { get; set; }
    public virtual RoomType? PreferredRoomType { get; set; }
    public virtual Room? AssignedRoom { get; set; }
    public virtual User? Reviewer { get; set; }
}

public enum RegistrationStatus
{
    Pending = 1,        // Chờ nộp / Chờ duyệt
    Submitted = 2,      // Đã nộp, chờ duyệt
    Approved = 3,       // Đã duyệt
    Rejected = 4,       // Từ chối
    Cancelled = 5,      // Hủy
    Expired = 6         // Hết hạn kỳ đăng ký
}