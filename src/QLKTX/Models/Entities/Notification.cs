namespace QLKTX.Models.Entities;

public class Notification : BaseEntity
{
    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;        // HTML content
    public NotificationType Type { get; set; } = NotificationType.Info;
    public NotificationTargetType TargetType { get; set; } = NotificationTargetType.All;
    public int? TargetId { get; set; }                  // RoleId/AreaId/RoomId/UserId
    public int? SentBy { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? ActionUrl { get; set; }              // Link bấm vào

    // Navigation
    public virtual User? Sender { get; set; }
    public virtual ICollection<UserNotification> UserNotifications { get; set; } = new List<UserNotification>();
}

public class UserNotification : BaseEntity
{
    public int NotificationId { get; set; }
    public int UserId { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }

    public virtual Notification Notification { get; set; } = null!;
    public virtual User User { get; set; } = null!;
}

public enum NotificationType
{
    Info = 1,
    Warning = 2,
    Success = 3,
    Error = 4,
    Announcement = 5
}

public enum NotificationTargetType
{
    All = 1,          // Tất cả
    Role = 2,         // Theo role (RoleId)
    Area = 3,         // Theo khu (AreaId)
    Room = 4,         // Theo phòng (RoomId)
    User = 5          // Cá nhân (UserId)
}