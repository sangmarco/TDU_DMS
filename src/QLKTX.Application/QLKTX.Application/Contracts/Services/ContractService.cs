using FluentValidation;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Application.Notifications.Services;
using QLKTX.Application.Registrations.Services;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Contracts.Services;

public interface IContractService
{
    Task<PagedResult<ContractDto>> GetPagedAsync(ContractFilterRequest filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ContractDto>> GetMyAsync(int studentId, CancellationToken cancellationToken = default);
    Task<Result<ContractDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ContractCandidateDto>> GetCandidatesAsync(CancellationToken cancellationToken = default);
    Task<Result<ContractCandidateDto>> GetCandidateAsync(int registrationId, CancellationToken cancellationToken = default);
    Task<Result<ContractDto>> CreateAsync(CreateContractRequest request, int adminId, CancellationToken cancellationToken = default);
    Task<Result<ContractDto>> SignAsync(int id, int actorId, bool isStaff = true, CancellationToken cancellationToken = default);
    Task<Result<ContractDto>> TerminateAsync(int id, int actorId, TerminateContractRequest request, CancellationToken cancellationToken = default);
    Task<Result<ContractDto>> RenewAsync(int id, int actorId, RenewContractRequest request, CancellationToken cancellationToken = default);
}

public class ContractService : IContractService
{
    private readonly IRepository<Contract> _contractRepository;
    private readonly IRepository<Invoice> _invoiceRepository;
    private readonly IRepository<InvoiceType> _invoiceTypeRepository;
    private readonly IRepository<Registration> _registrationRepository;
    private readonly IRepository<RegistrationPeriod> _periodRepository;
    private readonly IRepository<Room> _roomRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationDispatcher _notifications;
    private readonly IRegistrationService _registrationService;
    private readonly IValidator<CreateContractRequest> _createValidator;
    private readonly IValidator<TerminateContractRequest> _terminateValidator;
    private readonly IValidator<RenewContractRequest> _renewValidator;

    public ContractService(
        IRepository<Contract> contractRepository,
        IRepository<Invoice> invoiceRepository,
        IRepository<InvoiceType> invoiceTypeRepository,
        IRepository<Registration> registrationRepository,
        IRepository<RegistrationPeriod> periodRepository,
        IRepository<Room> roomRepository,
        IUnitOfWork unitOfWork,
        INotificationDispatcher notifications,
        IRegistrationService registrationService,
        IValidator<CreateContractRequest> createValidator,
        IValidator<TerminateContractRequest> terminateValidator,
        IValidator<RenewContractRequest> renewValidator)
    {
        _contractRepository = contractRepository;
        _invoiceRepository = invoiceRepository;
        _invoiceTypeRepository = invoiceTypeRepository;
        _registrationRepository = registrationRepository;
        _periodRepository = periodRepository;
        _roomRepository = roomRepository;
        _unitOfWork = unitOfWork;
        _notifications = notifications;
        _registrationService = registrationService;
        _createValidator = createValidator;
        _terminateValidator = terminateValidator;
        _renewValidator = renewValidator;
    }

    public async Task<PagedResult<ContractDto>> GetPagedAsync(ContractFilterRequest filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var specification = new ContractSpecification(
            studentId: filter.StudentId,
            roomId: filter.RoomId,
            status: filter.Status,
            periodId: filter.PeriodId,
            search: filter.Search);

        var (contracts, totalCount) = await _contractRepository.GetPagedAsync(
            specification, page, pageSize, cancellationToken);

        return new PagedResult<ContractDto>(
            contracts.Select(MapToDto).ToList(),
            totalCount,
            page,
            pageSize);
    }

    public async Task<IReadOnlyList<ContractDto>> GetMyAsync(int studentId, CancellationToken cancellationToken = default)
    {
        var contracts = await _contractRepository.GetAllAsync(
            new ContractSpecification(studentId: studentId), cancellationToken);

        return contracts
            .OrderByDescending(c => c.CreatedAt)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<Result<ContractDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var contract = await FindAsync(id, cancellationToken);
        return contract == null
            ? Result<ContractDto>.Failure("Hợp đồng không tồn tại", "CONTRACT_NOT_FOUND")
            : Result<ContractDto>.Success(MapToDto(contract));
    }

    public async Task<IReadOnlyList<ContractCandidateDto>> GetCandidatesAsync(CancellationToken cancellationToken = default)
    {
        var registrations = await _registrationRepository.GetAllAsync(
            new ApprovedRegistrationSpecification(), cancellationToken);

        var openContracts = await _contractRepository.GetAllAsync(
            c => c.Status == ContractStatus.Draft || c.Status == ContractStatus.Active, cancellationToken);

        var blocked = openContracts.Select(c => c.RegistrationId).ToHashSet();

        return registrations
            .Where(r => !blocked.Contains(r.Id))
            .Select(MapCandidate)
            .ToList();
    }

    public async Task<Result<ContractCandidateDto>> GetCandidateAsync(int registrationId, CancellationToken cancellationToken = default)
    {
        var registration = await FindRegistrationAsync(registrationId, cancellationToken);
        if (registration == null || registration.Status != RegistrationStatus.Approved)
        {
            return Result<ContractCandidateDto>.Failure(
                "Đăng ký không tồn tại hoặc chưa được duyệt", "REGISTRATION_NOT_APPROVED");
        }

        return Result<ContractCandidateDto>.Success(MapCandidate(registration));
    }

    public async Task<Result<ContractDto>> CreateAsync(CreateContractRequest request, int adminId, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_createValidator, request);
        if (validationError != null)
        {
            return Result<ContractDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var registration = await FindRegistrationAsync(request.RegistrationId, cancellationToken);
        if (registration == null)
        {
            return Result<ContractDto>.Failure("Đăng ký không tồn tại", "REGISTRATION_NOT_FOUND");
        }

        if (registration.Status != RegistrationStatus.Approved)
        {
            return Result<ContractDto>.Failure(
                "Chỉ có thể lập hợp đồng từ đăng ký đã duyệt", "REGISTRATION_NOT_APPROVED");
        }

        var existing = await _contractRepository.FirstOrDefaultAsync(
            c => c.RegistrationId == registration.Id &&
                 (c.Status == ContractStatus.Draft || c.Status == ContractStatus.Active),
            cancellationToken);

        if (existing != null)
        {
            return Result<ContractDto>.Failure(
                $"Đăng ký này đã có hợp đồng {existing.ContractCode}", "CONTRACT_EXISTS");
        }

        var roomId = request.RoomId ?? registration.AssignedRoomId;
        if (roomId == null)
        {
            var assigned = await _registrationService.AutoAssignRoomAsync(registration.Id, adminId, cancellationToken);
            if (!assigned.IsSuccess)
            {
                return Result<ContractDto>.Failure(assigned.Error ?? "Không thể phân phòng", assigned.ErrorCode);
            }

            registration = await FindRegistrationAsync(registration.Id, cancellationToken);
            roomId = registration!.AssignedRoomId;
            if (roomId == null)
            {
                return Result<ContractDto>.Failure("Đăng ký chưa được phân phòng", "REGISTRATION_NOT_ASSIGNED");
            }
        }

        var room = await FindRoomAsync(roomId.Value, cancellationToken);
        if (room == null)
        {
            return Result<ContractDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
        }

        if (room.Status != RoomStatus.Available)
        {
            return Result<ContractDto>.Failure(
                $"Phòng {room.RoomNumber} không khả dụng ({room.Status.ToDisplayName()})", "ROOM_NOT_AVAILABLE");
        }

        if (room.CurrentOccupancy >= room.Capacity)
        {
            return Result<ContractDto>.Failure($"Phòng {room.RoomNumber} đã đủ chỗ", "ROOM_FULL");
        }

        var period = registration.RegistrationPeriod;
        var startDate = NormalizeToUtc(request.StartDate ?? period.StartDate).Date;
        var endDate = NormalizeToUtc(request.EndDate ?? period.EndDate).Date;

        if (endDate <= startDate)
        {
            return Result<ContractDto>.Failure("Ngày kết thúc phải sau ngày bắt đầu", "INVALID_DATES");
        }

        if (startDate < period.StartDate.Date || endDate > period.EndDate.Date)
        {
            return Result<ContractDto>.Failure(
                $"Thời hạn hợp đồng phải nằm trong kỳ '{period.Name}' " +
                $"({period.StartDate:dd/MM/yyyy} - {period.EndDate:dd/MM/yyyy})",
                "DATES_OUTSIDE_PERIOD");
        }

        var monthlyRent = request.MonthlyRent ?? room.PricePerMonth ?? room.RoomType.BasePrice;
        if (monthlyRent <= 0)
        {
            return Result<ContractDto>.Failure("Chưa xác định được tiền thuê phòng", "INVALID_RENT");
        }

        var deposit = request.DepositAmount ?? monthlyRent;

        var contract = new Contract
        {
            ContractCode = await GenerateContractCodeAsync(cancellationToken),
            RegistrationId = registration.Id,
            StudentId = registration.StudentId,
            RoomId = room.Id,
            RegistrationPeriodId = registration.RegistrationPeriodId,
            StartDate = startDate,
            EndDate = endDate,
            MonthlyRent = monthlyRent,
            DepositAmount = deposit,
            Status = ContractStatus.Draft,
            CreatedBy = adminId
        };

        await _contractRepository.AddAsync(contract, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (registration.AssignedRoomId != room.Id)
        {
            registration.AssignedRoomId = room.Id;
            await _registrationRepository.UpdateAsync(registration, cancellationToken);
        }

        await CreateInitialInvoicesAsync(contract, adminId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            contract.StudentId,
            "Hợp đồng chờ ký",
            $"Hợp đồng {contract.ContractCode} cho phòng {room.RoomNumber} - {room.Area?.Name} đã được lập. Vui lòng ký hợp đồng.",
            NotificationType.Info,
            contract.Id, "Contract", cancellationToken);

        var created = await FindAsync(contract.Id, cancellationToken);
        return Result<ContractDto>.Success(MapToDto(created!));
    }

    public async Task<Result<ContractDto>> SignAsync(int id, int actorId, bool isStaff = true, CancellationToken cancellationToken = default)
    {
        var contract = await FindAsync(id, cancellationToken);
        if (contract == null)
        {
            return Result<ContractDto>.Failure("Hợp đồng không tồn tại", "CONTRACT_NOT_FOUND");
        }

        if (contract.Status != ContractStatus.Draft)
        {
            return Result<ContractDto>.Failure(
                $"Không thể ký hợp đồng ở trạng thái '{contract.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        if (contract.EndDate.Date < DateTime.UtcNow.Date)
        {
            return Result<ContractDto>.Failure("Hợp đồng đã hết hạn, không thể ký", "CONTRACT_EXPIRED");
        }

        var room = await FindRoomAsync(contract.RoomId, cancellationToken);
        if (room == null)
        {
            return Result<ContractDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
        }

        // Gia hạn: sinh viên vẫn giữ chỗ ở phòng cũ nên không cộng thêm chỗ
        var continued = await _contractRepository.FirstOrDefaultAsync(
            c => c.Id != contract.Id &&
                 c.StudentId == contract.StudentId &&
                 c.RoomId == contract.RoomId &&
                 (c.Status == ContractStatus.Active || c.Status == ContractStatus.Renewed),
            cancellationToken);

        if (continued == null)
        {
            if (room.Status is RoomStatus.Maintenance or RoomStatus.Locked)
            {
                return Result<ContractDto>.Failure(
                    $"Phòng {room.RoomNumber} đang {room.Status.ToDisplayName()}, không thể ký", "ROOM_NOT_AVAILABLE");
            }

            if (room.CurrentOccupancy >= room.Capacity)
            {
                return Result<ContractDto>.Failure($"Phòng {room.RoomNumber} đã đủ chỗ", "ROOM_FULL");
            }

            room.CurrentOccupancy += 1;
            room.Status = RoomStatus.Occupied;
            await _roomRepository.UpdateAsync(room, cancellationToken);
        }

        var now = DateTime.UtcNow;
        contract.Status = ContractStatus.Active;
        contract.SignedAt = now;
        if (isStaff)
        {
            contract.ApprovedBy = actorId;
            contract.ApprovedAt = now;
        }

        contract.UpdatedAt = now;
        await _contractRepository.UpdateAsync(contract, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            contract.StudentId,
            "Hợp đồng đã ký",
            $"Hợp đồng {contract.ContractCode} cho phòng {room.RoomNumber} - {contract.Room.Area?.Name} đã có hiệu lực.",
            NotificationType.ContractSigned,
            contract.Id, "Contract", cancellationToken);

        return Result<ContractDto>.Success(MapToDto(contract));
    }

    public async Task<Result<ContractDto>> TerminateAsync(int id, int actorId, TerminateContractRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_terminateValidator, request);
        if (validationError != null)
        {
            return Result<ContractDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var contract = await FindAsync(id, cancellationToken);
        if (contract == null)
        {
            return Result<ContractDto>.Failure("Hợp đồng không tồn tại", "CONTRACT_NOT_FOUND");
        }

        if (contract.Status is not (ContractStatus.Draft or ContractStatus.Active))
        {
            return Result<ContractDto>.Failure(
                $"Không thể chấm dứt hợp đồng ở trạng thái '{contract.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        if (contract.Status == ContractStatus.Active)
        {
            var room = await FindRoomAsync(contract.RoomId, cancellationToken);
            if (room != null && room.CurrentOccupancy > 0)
            {
                room.CurrentOccupancy -= 1;
                if (room.CurrentOccupancy == 0 && room.Status == RoomStatus.Occupied)
                {
                    room.Status = RoomStatus.Available;
                }

                await _roomRepository.UpdateAsync(room, cancellationToken);
            }
        }

        var now = DateTime.UtcNow;
        contract.Status = ContractStatus.Terminated;
        contract.TerminatedAt = now;
        contract.TerminationReason = request.Reason.Trim();
        contract.UpdatedAt = now;
        await _contractRepository.UpdateAsync(contract, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            contract.StudentId,
            "Hợp đồng bị chấm dứt",
            $"Hợp đồng {contract.ContractCode} đã bị chấm dứt. Lý do: {contract.TerminationReason}",
            NotificationType.Warning,
            contract.Id, "Contract", cancellationToken);

        return Result<ContractDto>.Success(MapToDto(contract));
    }

    public async Task<Result<ContractDto>> RenewAsync(int id, int actorId, RenewContractRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_renewValidator, request);
        if (validationError != null)
        {
            return Result<ContractDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var oldContract = await FindAsync(id, cancellationToken);
        if (oldContract == null)
        {
            return Result<ContractDto>.Failure("Hợp đồng không tồn tại", "CONTRACT_NOT_FOUND");
        }

        if (oldContract.Status is not (ContractStatus.Active or ContractStatus.Expired))
        {
            return Result<ContractDto>.Failure(
                $"Chỉ có thể gia hạn hợp đồng đang hiệu lực hoặc đã hết hạn (hiện tại: '{oldContract.Status.ToDisplayName()}')",
                "INVALID_STATUS");
        }

        var startDate = NormalizeToUtc(request.StartDate).Date;
        var endDate = NormalizeToUtc(request.EndDate).Date;

        if (endDate <= startDate)
        {
            return Result<ContractDto>.Failure("Ngày kết thúc phải sau ngày bắt đầu", "INVALID_DATES");
        }

        if (startDate < oldContract.EndDate.Date)
        {
            return Result<ContractDto>.Failure(
                $"Ngày bắt đầu mới phải từ {oldContract.EndDate:dd/MM/yyyy} trở đi", "INVALID_START_DATE");
        }

        var period = oldContract.RegistrationPeriod;
        if (startDate < period.StartDate.Date || endDate > period.EndDate.Date)
        {
            return Result<ContractDto>.Failure(
                $"Thời hạn gia hạn phải nằm trong kỳ '{period.Name}' " +
                $"({period.StartDate:dd/MM/yyyy} - {period.EndDate:dd/MM/yyyy})",
                "DATES_OUTSIDE_PERIOD");
        }

        var roomId = request.RoomId ?? oldContract.RoomId;
        var movedRoom = roomId != oldContract.RoomId;

        Room? newRoom = oldContract.Room;
        if (movedRoom)
        {
            newRoom = await FindRoomAsync(roomId, cancellationToken);
            if (newRoom == null)
            {
                return Result<ContractDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
            }

            if (newRoom.Status != RoomStatus.Available)
            {
                return Result<ContractDto>.Failure(
                    $"Phòng {newRoom.RoomNumber} không khả dụng ({newRoom.Status.ToDisplayName()})", "ROOM_NOT_AVAILABLE");
            }

            if (newRoom.CurrentOccupancy >= newRoom.Capacity)
            {
                return Result<ContractDto>.Failure($"Phòng {newRoom.RoomNumber} đã đủ chỗ", "ROOM_FULL");
            }

            var oldRoom = await FindRoomAsync(oldContract.RoomId, cancellationToken);
            if (oldRoom != null && oldRoom.CurrentOccupancy > 0)
            {
                oldRoom.CurrentOccupancy -= 1;
                if (oldRoom.CurrentOccupancy == 0 && oldRoom.Status == RoomStatus.Occupied)
                {
                    oldRoom.Status = RoomStatus.Available;
                }

                await _roomRepository.UpdateAsync(oldRoom, cancellationToken);
            }
        }

        var monthlyRent = request.MonthlyRent ?? oldContract.MonthlyRent;
        var now = DateTime.UtcNow;

        oldContract.Status = ContractStatus.Renewed;
        oldContract.UpdatedAt = now;
        await _contractRepository.UpdateAsync(oldContract, cancellationToken);

        var renewed = new Contract
        {
            ContractCode = await GenerateContractCodeAsync(cancellationToken),
            RegistrationId = oldContract.RegistrationId,
            StudentId = oldContract.StudentId,
            RoomId = roomId,
            RegistrationPeriodId = oldContract.RegistrationPeriodId,
            StartDate = startDate,
            EndDate = endDate,
            MonthlyRent = monthlyRent,
            DepositAmount = 0,
            Status = ContractStatus.Draft,
            CreatedBy = actorId
        };

        await _contractRepository.AddAsync(renewed, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            renewed.StudentId,
            "Hợp đồng gia hạn chờ ký",
            $"Hợp đồng {renewed.ContractCode} gia hạn từ {startDate:dd/MM/yyyy} đến {endDate:dd/MM/yyyy} đã được lập. Vui lòng ký hợp đồng.",
            NotificationType.Info,
            renewed.Id, "Contract", cancellationToken);

        var created = await FindAsync(renewed.Id, cancellationToken);
        return Result<ContractDto>.Success(MapToDto(created!));
    }

    private async Task CreateInitialInvoicesAsync(Contract contract, int adminId, CancellationToken cancellationToken)
    {
        var invoiceTypes = await _invoiceTypeRepository.GetAllAsync(cancellationToken);
        var depositType = invoiceTypes.FirstOrDefault(t => t.Code == "DEPOSIT");
        var roomFeeType = invoiceTypes.FirstOrDefault(t => t.Code == "ROOM_FEE");

        var year = DateTime.UtcNow.Year;
        var prefix = $"PT{year}";
        var existingCodes = await _invoiceRepository.GetAllAsync(
            i => i.InvoiceCode.StartsWith(prefix), cancellationToken);
        var sequence = existingCodes
            .Select(i => int.TryParse(i.InvoiceCode[prefix.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        var dueDate = contract.StartDate.AddDays(7);
        var billingMonth = contract.StartDate.ToString("yyyy-MM");

        if (depositType != null && contract.DepositAmount > 0)
        {
            sequence += 1;
            await _invoiceRepository.AddAsync(new Invoice
            {
                InvoiceCode = $"{prefix}{sequence:0000}",
                StudentId = contract.StudentId,
                RoomId = contract.RoomId,
                ContractId = contract.Id,
                InvoiceTypeId = depositType.Id,
                RegistrationPeriodId = contract.RegistrationPeriodId,
                BillingMonth = billingMonth,
                Amount = contract.DepositAmount,
                Status = InvoiceStatus.Unpaid,
                DueDate = dueDate,
                Notes = $"Tiền đặt cọc hợp đồng {contract.ContractCode}",
                CreatedBy = adminId
            }, cancellationToken);
        }

        if (roomFeeType != null)
        {
            sequence += 1;
            await _invoiceRepository.AddAsync(new Invoice
            {
                InvoiceCode = $"{prefix}{sequence:0000}",
                StudentId = contract.StudentId,
                RoomId = contract.RoomId,
                ContractId = contract.Id,
                InvoiceTypeId = roomFeeType.Id,
                RegistrationPeriodId = contract.RegistrationPeriodId,
                BillingMonth = billingMonth,
                Amount = contract.MonthlyRent,
                Status = InvoiceStatus.Unpaid,
                DueDate = dueDate,
                Notes = $"Tiền thuê tháng {contract.StartDate:MM/yyyy} - HĐ {contract.ContractCode}",
                CreatedBy = adminId
            }, cancellationToken);
        }
    }

    private async Task<string> GenerateContractCodeAsync(CancellationToken cancellationToken)
    {
        var prefix = $"HD{DateTime.UtcNow.Year}";
        var contracts = await _contractRepository.GetAllAsync(
            c => c.ContractCode.StartsWith(prefix), cancellationToken);

        var max = contracts
            .Select(c => int.TryParse(c.ContractCode[prefix.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefix}{max + 1:0000}";
    }

    private async Task<Contract?> FindAsync(int id, CancellationToken cancellationToken)
    {
        var contracts = await _contractRepository.GetAllAsync(
            new ContractSpecification(id: id), cancellationToken);
        return contracts.FirstOrDefault();
    }

    private async Task<Registration?> FindRegistrationAsync(int id, CancellationToken cancellationToken)
    {
        var registrations = await _registrationRepository.GetAllAsync(
            new RegistrationForContractSpecification(id), cancellationToken);
        return registrations.FirstOrDefault();
    }

    private async Task<Room?> FindRoomAsync(int id, CancellationToken cancellationToken)
    {
        var rooms = await _roomRepository.GetAllAsync(new RoomForContractSpecification(id), cancellationToken);
        return rooms.FirstOrDefault();
    }

    private static DateTime NormalizeToUtc(DateTime value)
        => value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private static string? GetValidationError<T>(IValidator<T> validator, T request)
    {
        var result = validator.Validate(request);
        return result.IsValid ? null : string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
    }

    private static ContractCandidateDto MapCandidate(Registration registration) => new()
    {
        RegistrationId = registration.Id,
        StudentId = registration.StudentId,
        StudentName = registration.Student.FullName,
        StudentCode = registration.Student.StudentCode,
        StudentClassName = registration.Student.ClassName,
        PeriodId = registration.RegistrationPeriodId,
        PeriodName = registration.RegistrationPeriod.Name,
        PeriodStartDate = registration.RegistrationPeriod.StartDate,
        PeriodEndDate = registration.RegistrationPeriod.EndDate,
        AssignedRoomId = registration.AssignedRoomId,
        AssignedRoomNumber = registration.AssignedRoom?.RoomNumber,
        AreaName = registration.AssignedRoom?.Area?.Name,
        RoomCapacity = registration.AssignedRoom?.Capacity,
        RoomPrice = registration.AssignedRoom == null
            ? null
            : registration.AssignedRoom.PricePerMonth ?? registration.AssignedRoom.RoomType?.BasePrice
    };

    private static ContractDto MapToDto(Contract contract) => new()
    {
        Id = contract.Id,
        ContractCode = contract.ContractCode,
        RegistrationId = contract.RegistrationId,
        StudentId = contract.StudentId,
        StudentName = contract.Student.FullName,
        StudentCode = contract.Student.StudentCode,
        StudentEmail = contract.Student.Email,
        StudentClassName = contract.Student.ClassName,
        StudentPhone = contract.Student.PhoneNumber,
        RoomId = contract.RoomId,
        RoomNumber = contract.Room.RoomNumber,
        RoomFloor = contract.Room.Floor,
        AreaName = contract.Room.Area?.Name ?? string.Empty,
        RoomTypeName = contract.Room.RoomType?.Name,
        RegistrationPeriodId = contract.RegistrationPeriodId,
        PeriodName = contract.RegistrationPeriod.Name,
        PeriodStartDate = contract.RegistrationPeriod.StartDate,
        PeriodEndDate = contract.RegistrationPeriod.EndDate,
        StartDate = contract.StartDate,
        EndDate = contract.EndDate,
        MonthlyRent = contract.MonthlyRent,
        DepositAmount = contract.DepositAmount,
        Status = contract.Status,
        SignedAt = contract.SignedAt,
        ApprovedById = contract.ApprovedBy,
        ApprovedByName = contract.Approver?.FullName,
        ApprovedAt = contract.ApprovedAt,
        TerminatedAt = contract.TerminatedAt,
        TerminationReason = contract.TerminationReason,
        ContractFileUrl = contract.ContractFileUrl,
        CreatedAt = contract.CreatedAt,
        Invoices = contract.Invoices
            .OrderBy(i => i.CreatedAt)
            .Select(i => new ContractInvoiceDto
            {
                Id = i.Id,
                InvoiceCode = i.InvoiceCode,
                InvoiceTypeName = i.InvoiceType?.Name ?? string.Empty,
                BillingMonth = i.BillingMonth,
                Amount = i.Amount,
                PaidAmount = i.PaidAmount,
                Status = i.Status,
                DueDate = i.DueDate
            })
            .ToList()
    };

    private sealed class ContractSpecification : BaseSpecification<Contract>
    {
        public ContractSpecification(
            int? id = null,
            int? studentId = null,
            int? roomId = null,
            ContractStatus? status = null,
            int? periodId = null,
            string? search = null)
        {
            var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

            AddCriteria(c =>
                (id == null || c.Id == id) &&
                (studentId == null || c.StudentId == studentId) &&
                (roomId == null || c.RoomId == roomId) &&
                (status == null || c.Status == status) &&
                (periodId == null || c.RegistrationPeriodId == periodId) &&
                (term == null ||
                 c.ContractCode.Contains(term) ||
                 c.Student.FullName.Contains(term) ||
                 (c.Student.StudentCode != null && c.Student.StudentCode.Contains(term)) ||
                 c.Room.RoomNumber.Contains(term)));

            AddInclude(c => c.Student);
            AddInclude(c => c.Room!);
            AddInclude("Room.Area");
            AddInclude("Room.RoomType");
            AddInclude(c => c.RegistrationPeriod);
            AddInclude(c => c.Approver!);
            AddInclude("Invoices.InvoiceType");
            ApplyOrderByDescending(c => c.CreatedAt);
        }
    }

    private sealed class ApprovedRegistrationSpecification : BaseSpecification<Registration>
    {
        public ApprovedRegistrationSpecification()
        {
            AddCriteria(r => r.Status == RegistrationStatus.Approved);
            AddInclude(r => r.Student);
            AddInclude(r => r.RegistrationPeriod);
            AddInclude(r => r.AssignedRoom!);
            AddInclude("AssignedRoom.Area");
            AddInclude("AssignedRoom.RoomType");
            ApplyOrderByDescending(r => r.CreatedAt);
        }
    }

    private sealed class RegistrationForContractSpecification : BaseSpecification<Registration>
    {
        public RegistrationForContractSpecification(int id)
        {
            AddCriteria(r => r.Id == id);
            AddInclude(r => r.Student);
            AddInclude(r => r.RegistrationPeriod);
            AddInclude(r => r.AssignedRoom!);
            AddInclude("AssignedRoom.Area");
            AddInclude("AssignedRoom.RoomType");
        }
    }

    private sealed class RoomForContractSpecification : BaseSpecification<Room>
    {
        public RoomForContractSpecification(int id)
        {
            AddCriteria(r => r.Id == id);
            AddInclude(r => r.Area);
            AddInclude(r => r.RoomType);
        }
    }
}
