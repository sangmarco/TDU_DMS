using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Notifications.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Notifications.Services;

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetMyAsync(int userId, NotificationPagedRequest request, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken = default);
    Task<Result> MarkReadAsync(int userId, int id, CancellationToken cancellationToken = default);
    Task<Result> MarkAllReadAsync(int userId, CancellationToken cancellationToken = default);
}

public interface INotificationDispatcher
{
    Task SendAsync(int userId, string title, string message, NotificationType type,
        int? referenceId = null, string? referenceType = null, CancellationToken cancellationToken = default);
}

public class NotificationService : INotificationService
{
    private readonly IRepository<Notification> _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(IRepository<Notification> notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<NotificationDto>> GetMyAsync(int userId, NotificationPagedRequest request, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var notifications = await _notificationRepository.GetAllAsync(n => n.UserId == userId, cancellationToken);
        var filtered = notifications.AsEnumerable();

        if (request.UnreadOnly == true)
        {
            filtered = filtered.Where(n => !n.IsRead);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            filtered = filtered.Where(n =>
                n.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                n.Message.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered.OrderByDescending(n => n.CreatedAt).ToList();
        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToDto)
            .ToList();

        return new PagedResult<NotificationDto>(items, ordered.Count, page, pageSize);
    }

    public async Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken = default)
    {
        var unread = await _notificationRepository.GetAllAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
        return unread.Count;
    }

    public async Task<Result> MarkReadAsync(int userId, int id, CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.GetByIdAsync(id, cancellationToken);
        if (notification == null || notification.UserId != userId)
        {
            return Result.Failure("Thông báo không tồn tại", "NOTIFICATION_NOT_FOUND");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _notificationRepository.UpdateAsync(notification, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> MarkAllReadAsync(int userId, CancellationToken cancellationToken = default)
    {
        var unread = await _notificationRepository.GetAllAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

        foreach (var notification in unread)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _notificationRepository.UpdateAsync(notification, cancellationToken);
        }

        if (unread.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public static NotificationDto MapToDto(Notification notification) => new()
    {
        Id = notification.Id,
        Title = notification.Title,
        Message = notification.Message,
        Type = notification.Type,
        ReferenceId = notification.ReferenceId,
        ReferenceType = notification.ReferenceType,
        IsRead = notification.IsRead,
        CreatedAt = notification.CreatedAt
    };
}

public class NotificationDispatcher : INotificationDispatcher
{
    private readonly IRepository<Notification> _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationPublisher _publisher;

    public NotificationDispatcher(
        IRepository<Notification> notificationRepository,
        IUnitOfWork unitOfWork,
        INotificationPublisher publisher)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
        _publisher = publisher;
    }

    public async Task SendAsync(int userId, string title, string message, NotificationType type,
        int? referenceId = null, string? referenceType = null, CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            ReferenceId = referenceId,
            ReferenceType = referenceType
        };

        await _notificationRepository.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _publisher.PublishAsync(userId, NotificationService.MapToDto(notification), cancellationToken);
    }
}
