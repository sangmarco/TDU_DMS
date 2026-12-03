using QLKTX.Application.Notifications.DTOs;

namespace QLKTX.Application.Notifications.Services;

/// <summary>
/// Đẩy thông báo realtime (SignalR) tới một người dùng.
/// </summary>
public interface INotificationPublisher
{
    Task PublishAsync(int userId, NotificationDto notification, CancellationToken cancellationToken = default);
}

public sealed class NullNotificationPublisher : INotificationPublisher
{
    public Task PublishAsync(int userId, NotificationDto notification, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
