using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class SystemConfig : BaseEntity
{
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsPublic { get; set; } = false;
}

public class AuditLog : BaseEntity
{
    public int? UserId { get; set; }
    public string Action { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public int? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public virtual User? User { get; set; }
}