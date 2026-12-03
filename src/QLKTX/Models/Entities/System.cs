namespace QLKTX.Models.Entities;

public class SystemConfig : BaseEntity
{
    public string Key { get; set; } = null!;            // SiteName, SmtpHost, VnpayTmnCode, MaxFileSize...
    public string Value { get; set; } = null!;          // Giá trị (JSON cho config phức tạp)
    public ConfigDataType DataType { get; set; } = ConfigDataType.String;
    public string? Description { get; set; }
    public bool IsPublic { get; set; } = false;         // Client có đọc được không
    public int? UpdatedBy { get; set; }

    public virtual User? Updater { get; set; }
}

public class AuditLog
{
    public long Id { get; set; }
    public int? UserId { get; set; }
    public string Action { get; set; } = null!;         // Create, Update, Delete, Login, Export, Approve, Reject
    public string EntityType { get; set; } = null!;     // Users, Rooms, Contracts, Invoices...
    public int EntityId { get; set; }
    public string? OldValues { get; set; }              // JSON
    public string? NewValues { get; set; }              // JSON
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public Guid CorrelationId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public virtual User? User { get; set; }
}

public class RoomDevice : BaseEntity
{
    public int RoomId { get; set; }
    public string DeviceName { get; set; } = null!;     // Điều hòa, Tủ lạnh, Bàn, Giường, Wifi Router
    public string? DeviceCode { get; set; }             // Mã tài sản
    public int Quantity { get; set; } = 1;
    public DeviceCondition Condition { get; set; } = DeviceCondition.Good;
    public DateTime? PurchaseDate { get; set; }
    public DateTime? WarrantyExpiry { get; set; }
    public string? Notes { get; set; }
    public DateTime? LastCheckedAt { get; set; }

    public virtual Room Room { get; set; } = null!;
}

public enum ConfigDataType
{
    String = 1,
    Int = 2,
    Bool = 3,
    Json = 4,
    Encrypted = 5
}

public enum DeviceCondition
{
    Good = 1,
    Damaged = 2,
    Missing = 3,
    Repaired = 4
}