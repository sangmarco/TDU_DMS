namespace QLKTX.Core.Common.Interfaces;

public interface IAuditContext
{
    int? UserId { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}
