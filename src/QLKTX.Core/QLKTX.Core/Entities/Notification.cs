using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class Notification : BaseEntity
{
    public int UserId { get; set; }
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public NotificationType Type { get; set; }
    public int? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }

    public virtual User User { get; set; } = null!;
}

public class UserNotification : BaseEntity
{
    public int UserId { get; set; }
    public int NotificationId { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }

    public virtual User User { get; set; } = null!;
    public virtual Notification Notification { get; set; } = null!;
}

public enum NotificationType
{
    Info = 1,
    Success = 2,
    Warning = 3,
    Error = 4,
    InvoiceDue = 5,
    InvoicePaid = 6,
    RegistrationApproved = 7,
    RegistrationRejected = 8,
    MaintenanceUpdate = 9,
    ContractExpiring = 10,
    ContractSigned = 11,
    RoomAssigned = 12
}