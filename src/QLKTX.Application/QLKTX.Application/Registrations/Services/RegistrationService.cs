using FluentValidation;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Notifications.Services;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Registrations.Services;

public interface IRegistrationService
{
    Task<Result<RegistrationDto>> SubmitAsync(int studentId, RegisterForRoomRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegistrationDto>> GetMyAsync(int studentId, CancellationToken cancellationToken = default);
    Task<PagedResult<RegistrationDto>> GetPagedAsync(RegistrationFilterRequest filter, CancellationToken cancellationToken = default);
    Task<Result<RegistrationDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<RegistrationDto>> ReviewAsync(int id, int reviewerId, ReviewRegistrationRequest request, CancellationToken cancellationToken = default);
    Task<Result<RegistrationDto>> AssignRoomAsync(int id, int reviewerId, int roomId, CancellationToken cancellationToken = default);
    Task<Result<RegistrationDto>> AutoAssignRoomAsync(int id, int reviewerId, CancellationToken cancellationToken = default);
}

public class RegistrationService : IRegistrationService
{
    private readonly IRepository<Registration> _registrationRepository;
    private readonly IRepository<RegistrationPeriod> _periodRepository;
    private readonly IRepository<Room> _roomRepository;
    private readonly IRepository<Area> _areaRepository;
    private readonly IRepository<RoomType> _roomTypeRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationDispatcher _notifications;
    private readonly IValidator<RegisterForRoomRequest> _submitValidator;
    private readonly IValidator<ReviewRegistrationRequest> _reviewValidator;

    public RegistrationService(
        IRepository<Registration> registrationRepository,
        IRepository<RegistrationPeriod> periodRepository,
        IRepository<Room> roomRepository,
        IRepository<Area> areaRepository,
        IRepository<RoomType> roomTypeRepository,
        IRepository<User> userRepository,
        IUnitOfWork unitOfWork,
        INotificationDispatcher notifications,
        IValidator<RegisterForRoomRequest> submitValidator,
        IValidator<ReviewRegistrationRequest> reviewValidator)
    {
        _registrationRepository = registrationRepository;
        _periodRepository = periodRepository;
        _roomRepository = roomRepository;
        _areaRepository = areaRepository;
        _roomTypeRepository = roomTypeRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _notifications = notifications;
        _submitValidator = submitValidator;
        _reviewValidator = reviewValidator;
    }

    public async Task<Result<RegistrationDto>> SubmitAsync(int studentId, RegisterForRoomRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_submitValidator, request);
        if (validationError != null)
        {
            return Result<RegistrationDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var student = await _userRepository.GetByIdAsync(studentId, cancellationToken);
        if (student == null || !student.IsActive)
        {
            return Result<RegistrationDto>.Failure("Sinh viên không tồn tại hoặc đã bị khóa", "STUDENT_NOT_FOUND");
        }

        var now = DateTime.UtcNow;
        var periods = await _periodRepository.GetAllAsync(cancellationToken);
        var period = periods
            .Where(p => p.IsActive && p.RegistrationOpen <= now && now <= p.RegistrationClose)
            .OrderBy(p => p.RegistrationClose)
            .FirstOrDefault();

        if (period == null)
        {
            return Result<RegistrationDto>.Failure("Hiện không có kỳ đăng ký nào đang mở", "PERIOD_NOT_OPEN");
        }

        var area = await _areaRepository.GetByIdAsync(request.PreferredAreaId, cancellationToken);
        if (area == null)
        {
            return Result<RegistrationDto>.Failure("Khu nhà mong muốn không tồn tại", "AREA_NOT_FOUND");
        }

        if (request.PreferredAreaId2.HasValue)
        {
            var area2 = await _areaRepository.GetByIdAsync(request.PreferredAreaId2.Value, cancellationToken);
            if (area2 == null)
            {
                return Result<RegistrationDto>.Failure("Khu nhà nguyện vọng 2 không tồn tại", "AREA_NOT_FOUND");
            }
        }

        if (request.PreferredRoomTypeId.HasValue)
        {
            var roomType = await _roomTypeRepository.GetByIdAsync(request.PreferredRoomTypeId.Value, cancellationToken);
            if (roomType == null)
            {
                return Result<RegistrationDto>.Failure("Loại phòng mong muốn không tồn tại", "ROOM_TYPE_NOT_FOUND");
            }
        }

        var existing = await _registrationRepository.FirstOrDefaultAsync(
            r => r.StudentId == studentId && r.RegistrationPeriodId == period.Id, cancellationToken);

        if (existing != null &&
            existing.Status is RegistrationStatus.Pending or RegistrationStatus.Submitted or RegistrationStatus.Approved)
        {
            return Result<RegistrationDto>.Failure(
                $"Bạn đã đăng ký kỳ '{period.Name}' rồi", "REGISTRATION_EXISTS");
        }

        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        if (existing != null)
        {
            // Cho phép đăng ký lại khi đăng ký cũ bị từ chối / hủy / hết hạn
            existing.PreferredAreaId = request.PreferredAreaId;
            existing.PreferredAreaId2 = request.PreferredAreaId2;
            existing.PreferredRoomTypeId = request.PreferredRoomTypeId;
            existing.PreferredFloor = request.PreferredFloor;
            existing.Notes = notes;
            existing.Status = RegistrationStatus.Submitted;
            existing.AssignedRoomId = null;
            existing.ReviewedBy = null;
            existing.ReviewedAt = null;
            existing.RejectionReason = null;

            await _registrationRepository.UpdateAsync(existing, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var updated = await FindRegistrationAsync(existing.Id, cancellationToken);
            return Result<RegistrationDto>.Success(MapToDto(updated!));
        }

        var registration = new Registration
        {
            StudentId = studentId,
            RegistrationPeriodId = period.Id,
            PreferredAreaId = request.PreferredAreaId,
            PreferredAreaId2 = request.PreferredAreaId2,
            PreferredRoomTypeId = request.PreferredRoomTypeId,
            PreferredFloor = request.PreferredFloor,
            Notes = notes,
            Status = RegistrationStatus.Submitted
        };

        await _registrationRepository.AddAsync(registration, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await FindRegistrationAsync(registration.Id, cancellationToken);
        return Result<RegistrationDto>.Success(MapToDto(created!));
    }

    public async Task<IReadOnlyList<RegistrationDto>> GetMyAsync(int studentId, CancellationToken cancellationToken = default)
    {
        var registrations = await _registrationRepository.GetAllAsync(
            new RegistrationSpecification(studentId: studentId), cancellationToken);

        return registrations
            .OrderByDescending(r => r.CreatedAt)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<PagedResult<RegistrationDto>> GetPagedAsync(RegistrationFilterRequest filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var specification = new RegistrationSpecification(
            periodId: filter.PeriodId,
            status: filter.Status,
            search: filter.Search);

        var (registrations, totalCount) = await _registrationRepository.GetPagedAsync(
            specification, page, pageSize, cancellationToken);

        return new PagedResult<RegistrationDto>(
            registrations.Select(MapToDto).ToList(),
            totalCount,
            page,
            pageSize);
    }

    public async Task<Result<RegistrationDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var registration = await FindRegistrationAsync(id, cancellationToken);
        return registration == null
            ? Result<RegistrationDto>.Failure("Đăng ký không tồn tại", "REGISTRATION_NOT_FOUND")
            : Result<RegistrationDto>.Success(MapToDto(registration));
    }

    public async Task<Result<RegistrationDto>> ReviewAsync(int id, int reviewerId, ReviewRegistrationRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_reviewValidator, request);
        if (validationError != null)
        {
            return Result<RegistrationDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var registration = await FindRegistrationAsync(id, cancellationToken);
        if (registration == null)
        {
            return Result<RegistrationDto>.Failure("Đăng ký không tồn tại", "REGISTRATION_NOT_FOUND");
        }

        if (!registration.Status.IsReviewable())
        {
            return Result<RegistrationDto>.Failure(
                $"Không thể duyệt đăng ký ở trạng thái '{registration.Status.ToDisplayName()}'",
                "INVALID_STATUS");
        }

        registration.Status = request.Approve ? RegistrationStatus.Approved : RegistrationStatus.Rejected;
        registration.RejectionReason = request.Approve ? null : request.RejectionReason!.Trim();
        registration.ReviewedBy = reviewerId;
        registration.ReviewedAt = DateTime.UtcNow;

        await _registrationRepository.UpdateAsync(registration, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var periodName = registration.RegistrationPeriod?.Name ?? "kỳ đăng ký";
        if (request.Approve)
        {
            await _notifications.SendAsync(
                registration.StudentId,
                "Đăng ký được duyệt",
                $"Đăng ký kỳ '{periodName}' của bạn đã được duyệt.",
                NotificationType.RegistrationApproved,
                registration.Id, "Registration", cancellationToken);
        }
        else
        {
            await _notifications.SendAsync(
                registration.StudentId,
                "Đăng ký bị từ chối",
                $"Đăng ký kỳ '{periodName}' bị từ chối. Lý do: {registration.RejectionReason}",
                NotificationType.RegistrationRejected,
                registration.Id, "Registration", cancellationToken);
        }

        return Result<RegistrationDto>.Success(MapToDto(registration));
    }

    public async Task<Result<RegistrationDto>> AssignRoomAsync(int id, int reviewerId, int roomId, CancellationToken cancellationToken = default)
    {
        var registration = await FindRegistrationAsync(id, cancellationToken);
        if (registration == null)
        {
            return Result<RegistrationDto>.Failure("Đăng ký không tồn tại", "REGISTRATION_NOT_FOUND");
        }

        if (registration.Status != RegistrationStatus.Approved)
        {
            return Result<RegistrationDto>.Failure(
                "Chỉ có thể phân phòng cho đăng ký đã duyệt", "REGISTRATION_NOT_APPROVED");
        }

        var rooms = await _roomRepository.GetAllAsync(new RoomWithAreaSpecification(roomId), cancellationToken);
        var room = rooms.FirstOrDefault();
        if (room == null)
        {
            return Result<RegistrationDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
        }

        if (registration.AssignedRoomId == roomId)
        {
            return Result<RegistrationDto>.Success(MapToDto(registration));
        }

        if (room.Status != RoomStatus.Available)
        {
            return Result<RegistrationDto>.Failure(
                $"Phòng {room.RoomNumber} không khả dụng ({room.Status.ToDisplayName()})", "ROOM_NOT_AVAILABLE");
        }

        var reserved = await GetReservedCountsAsync(cancellationToken);
        var usedSlots = room.CurrentOccupancy + reserved.GetValueOrDefault(room.Id);
        if (usedSlots >= room.Capacity)
        {
            return Result<RegistrationDto>.Failure($"Phòng {room.RoomNumber} đã đủ chỗ", "ROOM_FULL");
        }

        registration.AssignedRoomId = roomId;
        registration.ReviewedBy = reviewerId;
        registration.ReviewedAt = DateTime.UtcNow;

        await _registrationRepository.UpdateAsync(registration, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            registration.StudentId,
            "Đã phân phòng",
            $"Bạn đã được phân vào phòng {room.RoomNumber} - {room.Area?.Name}.",
            NotificationType.RoomAssigned,
            registration.Id, "Registration", cancellationToken);

        var updated = await FindRegistrationAsync(registration.Id, cancellationToken);
        return Result<RegistrationDto>.Success(MapToDto(updated!));
    }

    public async Task<Result<RegistrationDto>> AutoAssignRoomAsync(int id, int reviewerId, CancellationToken cancellationToken = default)
    {
        var registration = await FindRegistrationAsync(id, cancellationToken);
        if (registration == null)
        {
            return Result<RegistrationDto>.Failure("Đăng ký không tồn tại", "REGISTRATION_NOT_FOUND");
        }

        if (registration.Status != RegistrationStatus.Approved)
        {
            return Result<RegistrationDto>.Failure(
                "Chỉ có thể phân phòng cho đăng ký đã duyệt", "REGISTRATION_NOT_APPROVED");
        }

        if (registration.AssignedRoomId.HasValue)
        {
            return Result<RegistrationDto>.Failure("Đăng ký đã được phân phòng", "ALREADY_ASSIGNED");
        }

        var rooms = await _roomRepository.GetAllAsync(new RoomsWithAreaSpecification(), cancellationToken);
        var reserved = await GetReservedCountsAsync(cancellationToken);

        bool HasSlot(Room room)
            => room.Status == RoomStatus.Available &&
               room.CurrentOccupancy + reserved.GetValueOrDefault(room.Id) < room.Capacity;

        var candidates = rooms.Where(HasSlot).ToList();

        // Ưu tiên theo nguyện vọng: khu + loại + tầng, sau đó nới dần điều kiện
        var areaId = registration.PreferredAreaId;
        var roomTypeId = registration.PreferredRoomTypeId;
        var floor = registration.PreferredFloor;

        List<Room> Pick(Func<Room, bool> predicate) => candidates.Where(predicate)
            .OrderBy(r => r.Area!.SortOrder)
            .ThenBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .ToList();

        var matches = Pick(r =>
                (areaId == null || r.AreaId == areaId) &&
                (roomTypeId == null || r.RoomTypeId == roomTypeId) &&
                (floor == null || r.Floor == floor));

        if (matches.Count == 0)
        {
            matches = Pick(r =>
                (areaId == null || r.AreaId == areaId) &&
                (roomTypeId == null || r.RoomTypeId == roomTypeId));
        }

        if (matches.Count == 0)
        {
            matches = Pick(r => areaId == null || r.AreaId == areaId);
        }

        if (matches.Count == 0)
        {
            matches = Pick(_ => true);
        }

        if (matches.Count == 0)
        {
            return Result<RegistrationDto>.Failure("Không tìm được phòng phù hợp còn chỗ trống", "NO_ROOM_AVAILABLE");
        }

        return await AssignRoomAsync(id, reviewerId, matches[0].Id, cancellationToken);
    }

    private async Task<Registration?> FindRegistrationAsync(int id, CancellationToken cancellationToken)
    {
        var registrations = await _registrationRepository.GetAllAsync(
            new RegistrationSpecification(id: id), cancellationToken);
        return registrations.FirstOrDefault();
    }

    private async Task<Dictionary<int, int>> GetReservedCountsAsync(CancellationToken cancellationToken)
    {
        var assigned = await _registrationRepository.GetAllAsync(
            r => r.Status == RegistrationStatus.Approved && r.AssignedRoomId != null, cancellationToken);

        return assigned
            .GroupBy(r => r.AssignedRoomId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static string? GetValidationError<T>(IValidator<T> validator, T request)
    {
        var result = validator.Validate(request);
        return result.IsValid ? null : string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
    }

    private static RegistrationDto MapToDto(Registration registration) => new()
    {
        Id = registration.Id,
        StudentId = registration.StudentId,
        StudentName = registration.Student.FullName,
        StudentCode = registration.Student.StudentCode,
        StudentEmail = registration.Student.Email,
        StudentClassName = registration.Student.ClassName,
        RegistrationPeriodId = registration.RegistrationPeriodId,
        PeriodCode = registration.RegistrationPeriod.Code,
        PeriodName = registration.RegistrationPeriod.Name,
        PreferredAreaId = registration.PreferredAreaId,
        PreferredAreaName = registration.PreferredArea?.Name,
        PreferredAreaId2 = registration.PreferredAreaId2,
        PreferredArea2Name = registration.PreferredArea2?.Name,
        PreferredRoomTypeId = registration.PreferredRoomTypeId,
        PreferredRoomTypeName = registration.PreferredRoomType?.Name,
        PreferredFloor = registration.PreferredFloor,
        Status = registration.Status,
        AssignedRoomId = registration.AssignedRoomId,
        AssignedRoomNumber = registration.AssignedRoom?.RoomNumber,
        AssignedRoomAreaName = registration.AssignedRoom?.Area?.Name,
        ReviewedById = registration.ReviewedBy,
        ReviewedByName = registration.Reviewer?.FullName,
        ReviewedAt = registration.ReviewedAt,
        RejectionReason = registration.RejectionReason,
        Notes = registration.Notes,
        CreatedAt = registration.CreatedAt
    };

    private sealed class RegistrationSpecification : BaseSpecification<Registration>
    {
        public RegistrationSpecification(
            int? id = null,
            int? studentId = null,
            int? periodId = null,
            RegistrationStatus? status = null,
            string? search = null)
        {
            var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

            AddCriteria(r =>
                (id == null || r.Id == id) &&
                (studentId == null || r.StudentId == studentId) &&
                (periodId == null || r.RegistrationPeriodId == periodId) &&
                (status == null || r.Status == status) &&
                (term == null ||
                 r.Student.FullName.Contains(term) ||
                 (r.Student.StudentCode != null && r.Student.StudentCode.Contains(term)) ||
                 r.Student.UserName.Contains(term)));

            AddInclude(r => r.Student);
            AddInclude(r => r.RegistrationPeriod);
            AddInclude(r => r.PreferredArea!);
            AddInclude(r => r.PreferredArea2!);
            AddInclude(r => r.PreferredRoomType!);
            AddInclude(r => r.AssignedRoom!);
            AddInclude("AssignedRoom.Area");
            AddInclude(r => r.Reviewer!);
            ApplyOrderByDescending(r => r.CreatedAt);
        }
    }

    private sealed class RoomWithAreaSpecification : BaseSpecification<Room>
    {
        public RoomWithAreaSpecification(int id)
        {
            AddCriteria(r => r.Id == id);
            AddInclude(r => r.Area);
        }
    }

    private sealed class RoomsWithAreaSpecification : BaseSpecification<Room>
    {
        public RoomsWithAreaSpecification()
        {
            AddInclude(r => r.Area);
            AddInclude(r => r.RoomType);
        }
    }
}
