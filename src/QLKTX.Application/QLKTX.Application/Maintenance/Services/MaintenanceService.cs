using FluentValidation;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Maintenance.DTOs;
using QLKTX.Application.Notifications.Services;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Maintenance.Services;

public interface IMaintenanceService
{
    Task<Result<MaintenanceRequestDto>> CreateAsync(int studentId, CreateMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<MaintenanceRequestDto>> GetMyAsync(int studentId, MaintenanceFilterRequest filter, CancellationToken cancellationToken = default);
    Task<PagedResult<MaintenanceRequestDto>> GetPagedAsync(MaintenanceFilterRequest filter, CancellationToken cancellationToken = default);
    Task<Result<MaintenanceRequestDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<MaintenanceRequestDto>> AssignAsync(int id, int actorId, AssignMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<Result<MaintenanceRequestDto>> UpdateProgressAsync(int id, int actorId, UpdateMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<Result<MaintenanceRequestDto>> CompleteAsync(int id, int actorId, CompleteMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<Result<MaintenanceRequestDto>> RejectAsync(int id, int actorId, RejectMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<Result<MaintenanceRequestDto>> CancelAsync(int id, int studentId, CancellationToken cancellationToken = default);
    Task<Result<MaintenanceRequestDto>> RateAsync(int id, int studentId, RateMaintenanceRequest request, CancellationToken cancellationToken = default);
}

public class MaintenanceService : IMaintenanceService
{
    private readonly IRepository<MaintenanceRequest> _requestRepository;
    private readonly IRepository<Contract> _contractRepository;
    private readonly IRepository<Room> _roomRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationDispatcher _notifications;
    private readonly IValidator<CreateMaintenanceRequest> _createValidator;
    private readonly IValidator<AssignMaintenanceRequest> _assignValidator;
    private readonly IValidator<UpdateMaintenanceRequest> _updateValidator;
    private readonly IValidator<CompleteMaintenanceRequest> _completeValidator;
    private readonly IValidator<RejectMaintenanceRequest> _rejectValidator;
    private readonly IValidator<RateMaintenanceRequest> _rateValidator;

    public MaintenanceService(
        IRepository<MaintenanceRequest> requestRepository,
        IRepository<Contract> contractRepository,
        IRepository<Room> roomRepository,
        IRepository<User> userRepository,
        IUnitOfWork unitOfWork,
        INotificationDispatcher notifications,
        IValidator<CreateMaintenanceRequest> createValidator,
        IValidator<AssignMaintenanceRequest> assignValidator,
        IValidator<UpdateMaintenanceRequest> updateValidator,
        IValidator<CompleteMaintenanceRequest> completeValidator,
        IValidator<RejectMaintenanceRequest> rejectValidator,
        IValidator<RateMaintenanceRequest> rateValidator)
    {
        _requestRepository = requestRepository;
        _contractRepository = contractRepository;
        _roomRepository = roomRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _notifications = notifications;
        _createValidator = createValidator;
        _assignValidator = assignValidator;
        _updateValidator = updateValidator;
        _completeValidator = completeValidator;
        _rejectValidator = rejectValidator;
        _rateValidator = rateValidator;
    }

    public async Task<Result<MaintenanceRequestDto>> CreateAsync(
        int studentId, CreateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_createValidator, request);
        if (validationError != null)
        {
            return Result<MaintenanceRequestDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var student = await _userRepository.GetByIdAsync(studentId, cancellationToken);
        if (student == null || !student.IsActive)
        {
            return Result<MaintenanceRequestDto>.Failure("Sinh viên không tồn tại hoặc đã bị khóa", "STUDENT_NOT_FOUND");
        }

        var contracts = await _contractRepository.GetAllAsync(
            c => c.StudentId == studentId && c.Status == ContractStatus.Active, cancellationToken);
        var contract = contracts.OrderByDescending(c => c.StartDate).FirstOrDefault();
        if (contract == null)
        {
            return Result<MaintenanceRequestDto>.Failure(
                "Bạn cần có hợp đồng đang hiệu lực để gửi yêu cầu sửa chữa", "NO_ACTIVE_CONTRACT");
        }

        if (request.RoomId.HasValue && request.RoomId.Value != contract.RoomId)
        {
            return Result<MaintenanceRequestDto>.Failure(
                "Phòng không khớp với phòng trong hợp đồng của bạn", "ROOM_NOT_ASSIGNED");
        }

        var room = await _roomRepository.GetByIdAsync(contract.RoomId, cancellationToken);
        if (room == null)
        {
            return Result<MaintenanceRequestDto>.Failure("Không tìm thấy phòng", "ROOM_NOT_FOUND");
        }

        var (prefix, sequence) = await GetRequestCodeSequenceAsync(cancellationToken);
        var now = DateTime.UtcNow;

        var entity = new MaintenanceRequest
        {
            RequestCode = $"{prefix}{sequence + 1:0000}",
            StudentId = studentId,
            RoomId = room.Id,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Priority = (MaintenancePriority)request.Priority,
            Category = request.Category.Trim(),
            Status = MaintenanceStatus.Submitted,
            CreatedBy = studentId,
            CreatedAt = now
        };

        entity.Updates.Add(new MaintenanceUpdate
        {
            Status = MaintenanceStatus.Submitted,
            Description = entity.Description,
            ImageUrls = string.IsNullOrWhiteSpace(request.ImageUrls) ? null : request.ImageUrls.Trim(),
            UpdaterId = studentId,
            CreatedBy = studentId,
            CreatedAt = now
        });

        await _requestRepository.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(studentId, "Đã gửi yêu cầu sửa chữa",
            $"Yêu cầu {entity.RequestCode} - {entity.Title} đã được gửi tới ban quản lý.",
            NotificationType.Success, entity.Id, "Maintenance", cancellationToken);

        var staff = await _userRepository.GetAllAsync(
            u => (u.RoleId == 1 || u.RoleId == 2) && u.IsActive, cancellationToken);
        foreach (var member in staff)
        {
            await _notifications.SendAsync(member.Id, "Yêu cầu sửa chữa mới",
                $"Yêu cầu {entity.RequestCode} - {entity.Title} tại phòng {room.RoomNumber} cần được xử lý.",
                NotificationType.MaintenanceUpdate, entity.Id, "Maintenance", cancellationToken);
        }

        var created = await FindAsync(entity.Id, cancellationToken);
        return Result<MaintenanceRequestDto>.Success(MapToDto(created ?? entity));
    }

    public async Task<PagedResult<MaintenanceRequestDto>> GetMyAsync(
        int studentId, MaintenanceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        filter.StudentId = studentId;
        return await GetPagedAsync(filter, cancellationToken);
    }

    public async Task<PagedResult<MaintenanceRequestDto>> GetPagedAsync(
        MaintenanceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var specification = new MaintenanceRequestSpecification(
            status: filter.Status,
            priority: filter.Priority,
            studentId: filter.StudentId,
            roomId: filter.RoomId,
            assignedTo: filter.AssignedTo,
            category: filter.Category,
            search: filter.Search);

        var (items, total) = await _requestRepository.GetPagedAsync(specification, page, pageSize, cancellationToken);
        return new PagedResult<MaintenanceRequestDto>(
            items.Select(MapToDto).ToList(), total, page, pageSize);
    }

    public async Task<Result<MaintenanceRequestDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, cancellationToken);
        return entity == null
            ? Result<MaintenanceRequestDto>.Failure("Không tìm thấy yêu cầu sửa chữa", "NOT_FOUND")
            : Result<MaintenanceRequestDto>.Success(MapToDto(entity));
    }

    public async Task<Result<MaintenanceRequestDto>> AssignAsync(
        int id, int actorId, AssignMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_assignValidator, request);
        if (validationError != null)
        {
            return Result<MaintenanceRequestDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var entity = await FindAsync(id, cancellationToken);
        if (entity == null)
        {
            return Result<MaintenanceRequestDto>.Failure("Không tìm thấy yêu cầu sửa chữa", "NOT_FOUND");
        }

        if (entity.Status is not (MaintenanceStatus.Submitted or MaintenanceStatus.Assigned))
        {
            return Result<MaintenanceRequestDto>.Failure(
                $"Không thể phân công yêu cầu ở trạng thái '{entity.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        var assignee = await _userRepository.GetByIdAsync(request.AssignedTo, cancellationToken);
        if (assignee == null || !assignee.IsActive || assignee.RoleId == 3)
        {
            return Result<MaintenanceRequestDto>.Failure(
                "Nhân viên xử lý không hợp lệ", "ASSIGNEE_NOT_FOUND");
        }

        entity.AssignedTo = assignee.Id;
        entity.EstimatedCost = request.EstimatedCost ?? entity.EstimatedCost;
        entity.Status = MaintenanceStatus.Assigned;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = actorId;

        entity.Updates.Add(new MaintenanceUpdate
        {
            Status = MaintenanceStatus.Assigned,
            Description = $"Phân công cho {assignee.FullName}" +
                          (request.EstimatedCost.HasValue ? $" (dự kiến {request.EstimatedCost.Value:N0} đ)" : string.Empty),
            UpdaterId = actorId,
            CreatedBy = actorId,
            CreatedAt = entity.UpdatedAt.Value
        });

        await _requestRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(entity.StudentId, "Yêu cầu sửa chữa đã được phân công",
            $"Yêu cầu {entity.RequestCode} đã được phân công cho {assignee.FullName}.",
            NotificationType.MaintenanceUpdate, entity.Id, "Maintenance", cancellationToken);

        return Result<MaintenanceRequestDto>.Success(MapToDto(entity));
    }

    public async Task<Result<MaintenanceRequestDto>> UpdateProgressAsync(
        int id, int actorId, UpdateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_updateValidator, request);
        if (validationError != null)
        {
            return Result<MaintenanceRequestDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var entity = await FindAsync(id, cancellationToken);
        if (entity == null)
        {
            return Result<MaintenanceRequestDto>.Failure("Không tìm thấy yêu cầu sửa chữa", "NOT_FOUND");
        }

        var target = (MaintenanceStatus)request.Status;
        if (!entity.Status.CanTransitionTo(target))
        {
            return Result<MaintenanceRequestDto>.Failure(
                $"Không thể chuyển từ '{entity.Status.ToDisplayName()}' sang '{target.ToDisplayName()}'", "INVALID_STATUS");
        }

        var now = DateTime.UtcNow;
        entity.Status = target;
        entity.EstimatedCost = request.EstimatedCost ?? entity.EstimatedCost;
        entity.ActualCost = request.ActualCost ?? entity.ActualCost;
        entity.UpdatedAt = now;
        entity.UpdatedBy = actorId;

        if (target == MaintenanceStatus.InProgress && entity.StartedAt == null)
        {
            entity.StartedAt = now;
        }

        entity.Updates.Add(new MaintenanceUpdate
        {
            Status = target,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            ImageUrls = string.IsNullOrWhiteSpace(request.ImageUrls) ? null : request.ImageUrls.Trim(),
            UpdaterId = actorId,
            CreatedBy = actorId,
            CreatedAt = now
        });

        await _requestRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await NotifyStudentAsync(entity, $"Yêu cầu {entity.RequestCode} chuyển sang '{target.ToDisplayName()}'.",
            NotificationType.MaintenanceUpdate, cancellationToken);

        return Result<MaintenanceRequestDto>.Success(MapToDto(entity));
    }

    public async Task<Result<MaintenanceRequestDto>> CompleteAsync(
        int id, int actorId, CompleteMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_completeValidator, request);
        if (validationError != null)
        {
            return Result<MaintenanceRequestDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var entity = await FindAsync(id, cancellationToken);
        if (entity == null)
        {
            return Result<MaintenanceRequestDto>.Failure("Không tìm thấy yêu cầu sửa chữa", "NOT_FOUND");
        }

        if (!entity.Status.CanTransitionTo(MaintenanceStatus.Completed))
        {
            return Result<MaintenanceRequestDto>.Failure(
                $"Không thể hoàn thành yêu cầu ở trạng thái '{entity.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        var now = DateTime.UtcNow;
        entity.Status = MaintenanceStatus.Completed;
        entity.CompletedAt = now;
        entity.ActualCost = request.ActualCost ?? entity.ActualCost;
        entity.UpdatedAt = now;
        entity.UpdatedBy = actorId;

        entity.Updates.Add(new MaintenanceUpdate
        {
            Status = MaintenanceStatus.Completed,
            Description = string.IsNullOrWhiteSpace(request.Description) ? "Đã hoàn thành xử lý" : request.Description.Trim(),
            ImageUrls = string.IsNullOrWhiteSpace(request.ImageUrls) ? null : request.ImageUrls.Trim(),
            UpdaterId = actorId,
            CreatedBy = actorId,
            CreatedAt = now
        });

        await _requestRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(entity.StudentId, "Yêu cầu sửa chữa hoàn thành",
            $"Yêu cầu {entity.RequestCode} đã được xử lý xong. Hãy đánh giá chất lượng phục vụ.",
            NotificationType.Success, entity.Id, "Maintenance", cancellationToken);

        return Result<MaintenanceRequestDto>.Success(MapToDto(entity));
    }

    public async Task<Result<MaintenanceRequestDto>> RejectAsync(
        int id, int actorId, RejectMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_rejectValidator, request);
        if (validationError != null)
        {
            return Result<MaintenanceRequestDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var entity = await FindAsync(id, cancellationToken);
        if (entity == null)
        {
            return Result<MaintenanceRequestDto>.Failure("Không tìm thấy yêu cầu sửa chữa", "NOT_FOUND");
        }

        if (!entity.Status.CanTransitionTo(MaintenanceStatus.Rejected))
        {
            return Result<MaintenanceRequestDto>.Failure(
                $"Không thể từ chối yêu cầu ở trạng thái '{entity.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        var now = DateTime.UtcNow;
        entity.Status = MaintenanceStatus.Rejected;
        entity.RejectionReason = request.Reason.Trim();
        entity.UpdatedAt = now;
        entity.UpdatedBy = actorId;

        entity.Updates.Add(new MaintenanceUpdate
        {
            Status = MaintenanceStatus.Rejected,
            Description = request.Reason.Trim(),
            UpdaterId = actorId,
            CreatedBy = actorId,
            CreatedAt = now
        });

        await _requestRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(entity.StudentId, "Yêu cầu sửa chữa bị từ chối",
            $"Yêu cầu {entity.RequestCode} bị từ chối: {entity.RejectionReason}",
            NotificationType.Warning, entity.Id, "Maintenance", cancellationToken);

        return Result<MaintenanceRequestDto>.Success(MapToDto(entity));
    }

    public async Task<Result<MaintenanceRequestDto>> CancelAsync(
        int id, int studentId, CancellationToken cancellationToken = default)
    {
        var entity = await FindAsync(id, cancellationToken);
        if (entity == null)
        {
            return Result<MaintenanceRequestDto>.Failure("Không tìm thấy yêu cầu sửa chữa", "NOT_FOUND");
        }

        if (entity.StudentId != studentId)
        {
            return Result<MaintenanceRequestDto>.Failure("Bạn không có quyền hủy yêu cầu này", "FORBIDDEN");
        }

        if (!entity.Status.CanTransitionTo(MaintenanceStatus.Cancelled))
        {
            return Result<MaintenanceRequestDto>.Failure(
                $"Không thể hủy yêu cầu ở trạng thái '{entity.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        var now = DateTime.UtcNow;
        entity.Status = MaintenanceStatus.Cancelled;
        entity.UpdatedAt = now;
        entity.UpdatedBy = studentId;

        entity.Updates.Add(new MaintenanceUpdate
        {
            Status = MaintenanceStatus.Cancelled,
            Description = "Sinh viên hủy yêu cầu",
            UpdaterId = studentId,
            CreatedBy = studentId,
            CreatedAt = now
        });

        await _requestRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MaintenanceRequestDto>.Success(MapToDto(entity));
    }

    public async Task<Result<MaintenanceRequestDto>> RateAsync(
        int id, int studentId, RateMaintenanceRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_rateValidator, request);
        if (validationError != null)
        {
            return Result<MaintenanceRequestDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var entity = await FindAsync(id, cancellationToken);
        if (entity == null)
        {
            return Result<MaintenanceRequestDto>.Failure("Không tìm thấy yêu cầu sửa chữa", "NOT_FOUND");
        }

        if (entity.StudentId != studentId)
        {
            return Result<MaintenanceRequestDto>.Failure("Bạn không có quyền đánh giá yêu cầu này", "FORBIDDEN");
        }

        if (entity.Status != MaintenanceStatus.Completed)
        {
            return Result<MaintenanceRequestDto>.Failure(
                "Chỉ có thể đánh giá yêu cầu đã hoàn thành", "INVALID_STATUS");
        }

        if (entity.StudentRating != null)
        {
            return Result<MaintenanceRequestDto>.Failure("Yêu cầu này đã được đánh giá", "RATE_EXISTS");
        }

        entity.StudentRating = request.Rating;
        entity.StudentFeedback = string.IsNullOrWhiteSpace(request.Feedback) ? null : request.Feedback.Trim();
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = studentId;

        await _requestRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<MaintenanceRequestDto>.Success(MapToDto(entity));
    }

    private async Task NotifyStudentAsync(
        MaintenanceRequest entity, string message, NotificationType type, CancellationToken cancellationToken)
        => await _notifications.SendAsync(entity.StudentId, "Cập nhật yêu cầu sửa chữa",
            message, type, entity.Id, "Maintenance", cancellationToken);

    private async Task<MaintenanceRequest?> FindAsync(int id, CancellationToken cancellationToken)
    {
        var items = await _requestRepository.GetAllAsync(
            new MaintenanceRequestSpecification(id: id), cancellationToken);
        return items.FirstOrDefault();
    }

    private async Task<(string Prefix, int Sequence)> GetRequestCodeSequenceAsync(CancellationToken cancellationToken)
    {
        var prefix = $"YC{DateTime.UtcNow.Year}";
        var codes = await _requestRepository.GetAllAsync(
            r => r.RequestCode.StartsWith(prefix), cancellationToken);

        var max = codes
            .Select(r => int.TryParse(r.RequestCode[prefix.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return (prefix, max);
    }

    private static string? GetValidationError<T>(IValidator<T> validator, T request)
    {
        var result = validator.Validate(request);
        return result.IsValid ? null : string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
    }

    private static MaintenanceRequestDto MapToDto(MaintenanceRequest entity) => new()
    {
        Id = entity.Id,
        RequestCode = entity.RequestCode,
        StudentId = entity.StudentId,
        StudentName = entity.Student?.FullName ?? string.Empty,
        StudentCode = entity.Student?.StudentCode,
        StudentClassName = entity.Student?.ClassName,
        RoomId = entity.RoomId,
        RoomNumber = entity.Room?.RoomNumber ?? string.Empty,
        AreaName = entity.Room?.Area?.Name,
        Title = entity.Title,
        Description = entity.Description,
        Priority = entity.Priority,
        Category = entity.Category,
        Status = entity.Status,
        AssignedTo = entity.AssignedTo,
        AssigneeName = entity.Assignee?.FullName,
        EstimatedCost = entity.EstimatedCost,
        ActualCost = entity.ActualCost,
        StartedAt = entity.StartedAt,
        CompletedAt = entity.CompletedAt,
        RejectionReason = entity.RejectionReason,
        StudentRating = entity.StudentRating,
        StudentFeedback = entity.StudentFeedback,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt,
        Updates = entity.Updates
            .OrderBy(u => u.CreatedAt)
            .Select(u => new MaintenanceUpdateDto
            {
                Id = u.Id,
                Status = u.Status,
                Description = u.Description,
                ImageUrls = u.ImageUrls,
                UpdaterName = u.Updater?.FullName,
                CreatedAt = u.CreatedAt
            })
            .ToList()
    };

    private sealed class MaintenanceRequestSpecification : BaseSpecification<MaintenanceRequest>
    {
        public MaintenanceRequestSpecification(
            int? id = null,
            MaintenanceStatus? status = null,
            MaintenancePriority? priority = null,
            int? studentId = null,
            int? roomId = null,
            int? assignedTo = null,
            string? category = null,
            string? search = null)
        {
            var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

            AddCriteria(r =>
                (id == null || r.Id == id) &&
                (status == null || r.Status == status) &&
                (priority == null || r.Priority == priority) &&
                (studentId == null || r.StudentId == studentId) &&
                (roomId == null || r.RoomId == roomId) &&
                (assignedTo == null || r.AssignedTo == assignedTo) &&
                (category == null || r.Category == category) &&
                (term == null ||
                 r.RequestCode.Contains(term) ||
                 r.Title.Contains(term) ||
                 r.Student.FullName.Contains(term) ||
                 (r.Student.StudentCode != null && r.Student.StudentCode.Contains(term)) ||
                 r.Room.RoomNumber.Contains(term)));

            AddInclude(r => r.Student);
            AddInclude(r => r.Room);
            AddInclude("Room.Area");
            AddInclude(r => r.Assignee!);
            AddInclude("Updates.Updater");
            ApplyOrderByDescending(r => r.CreatedAt);
        }
    }
}
