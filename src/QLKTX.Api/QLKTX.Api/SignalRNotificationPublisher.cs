using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.SignalR;
using QLKTX.Api.Hubs;
using QLKTX.Application.Notifications.DTOs;
using QLKTX.Application.Notifications.Services;

namespace QLKTX.Api;

public class SignalRNotificationPublisher : INotificationPublisher
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationPublisher(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task PublishAsync(int userId, NotificationDto notification, CancellationToken cancellationToken = default)
        => _hubContext.Clients.Group($"user:{userId}").SendAsync("notification", notification, cancellationToken);
}

public class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
        => connection.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
}
