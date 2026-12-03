using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class RegistrationPeriod : BaseEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime RegistrationOpen { get; set; }
    public DateTime RegistrationClose { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    public virtual ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}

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
    Pending = 1,
    Submitted = 2,
    Approved = 3,
    Rejected = 4,
    Cancelled = 5,
    Expired = 6
}

public static class RegistrationStatusExtensions
{
    public static string ToDisplayName(this RegistrationStatus status) => status switch
    {
        RegistrationStatus.Pending => "Chờ duyệt",
        RegistrationStatus.Submitted => "Đã gửi",
        RegistrationStatus.Approved => "Đã duyệt",
        RegistrationStatus.Rejected => "Từ chối",
        RegistrationStatus.Cancelled => "Đã hủy",
        RegistrationStatus.Expired => "Hết hạn",
        _ => status.ToString()
    };

    public static bool IsReviewable(this RegistrationStatus status)
        => status is RegistrationStatus.Pending or RegistrationStatus.Submitted;
}