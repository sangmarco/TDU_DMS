using QLKTX.Application.Common.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Notifications.DTOs;

public class NotificationDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public NotificationType Type { get; set; }
    public int? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UnreadCountDto
{
    public int Unread { get; set; }
}

public class NotificationPagedRequest : PagedRequest
{
    public bool? UnreadOnly { get; set; }
}
