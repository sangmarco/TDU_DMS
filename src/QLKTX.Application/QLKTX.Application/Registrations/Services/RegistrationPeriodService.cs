using FluentValidation;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Registrations.Services;

public interface IRegistrationPeriodService
{
    Task<IReadOnlyList<RegistrationPeriodDto>> GetAllAsync(bool includeInactive = true, CancellationToken cancellationToken = default);
    Task<PagedResult<RegistrationPeriodDto>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Result<RegistrationPeriodDto>> GetOpenAsync(CancellationToken cancellationToken = default);
    Task<Result<RegistrationPeriodDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<RegistrationPeriodDto>> CreateAsync(RegistrationPeriodRequest request, CancellationToken cancellationToken = default);
    Task<Result<RegistrationPeriodDto>> UpdateAsync(int id, RegistrationPeriodRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class RegistrationPeriodService : IRegistrationPeriodService
{
    private readonly IRepository<RegistrationPeriod> _periodRepository;
    private readonly IRepository<Registration> _registrationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RegistrationPeriodRequest> _validator;

    public RegistrationPeriodService(
        IRepository<RegistrationPeriod> periodRepository,
        IRepository<Registration> registrationRepository,
        IUnitOfWork unitOfWork,
        IValidator<RegistrationPeriodRequest> validator)
    {
        _periodRepository = periodRepository;
        _registrationRepository = registrationRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<RegistrationPeriodDto>> GetAllAsync(bool includeInactive = true, CancellationToken cancellationToken = default)
    {
        var periods = await _periodRepository.GetAllAsync(cancellationToken);
        var counts = await GetRegistrationCountsAsync(cancellationToken);

        return periods
            .Where(p => includeInactive || p.IsActive)
            .OrderByDescending(p => p.StartDate)
            .Select(p => MapToDto(p, counts.GetValueOrDefault(p.Id)))
            .ToList();
    }

    public async Task<PagedResult<RegistrationPeriodDto>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var periods = await _periodRepository.GetAllAsync(cancellationToken);
        var counts = await GetRegistrationCountsAsync(cancellationToken);

        var filtered = periods.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(p =>
                p.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered.OrderByDescending(p => p.StartDate).ToList();
        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => MapToDto(p, counts.GetValueOrDefault(p.Id)))
            .ToList();

        return new PagedResult<RegistrationPeriodDto>(items, ordered.Count, page, pageSize);
    }

    public async Task<Result<RegistrationPeriodDto>> GetOpenAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var periods = await _periodRepository.GetAllAsync(cancellationToken);
        var open = periods
            .Where(p => p.IsActive && p.RegistrationOpen <= now && now <= p.RegistrationClose)
            .OrderBy(p => p.RegistrationClose)
            .FirstOrDefault();

        if (open == null)
        {
            return Result<RegistrationPeriodDto>.Failure("Hiện không có kỳ đăng ký nào đang mở", "PERIOD_NOT_OPEN");
        }

        var counts = await GetRegistrationCountsAsync(cancellationToken);
        return Result<RegistrationPeriodDto>.Success(MapToDto(open, counts.GetValueOrDefault(open.Id)));
    }

    public async Task<Result<RegistrationPeriodDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var period = await _periodRepository.GetByIdAsync(id, cancellationToken);
        if (period == null)
        {
            return Result<RegistrationPeriodDto>.Failure("Kỳ đăng ký không tồn tại", "PERIOD_NOT_FOUND");
        }

        var counts = await GetRegistrationCountsAsync(cancellationToken);
        return Result<RegistrationPeriodDto>.Success(MapToDto(period, counts.GetValueOrDefault(period.Id)));
    }

    public async Task<Result<RegistrationPeriodDto>> CreateAsync(RegistrationPeriodRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(request);
        if (validationError != null)
        {
            return Result<RegistrationPeriodDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var code = request.Code.Trim();
        var existing = await _periodRepository.FirstOrDefaultAsync(p => p.Code == code, cancellationToken);
        if (existing != null)
        {
            return Result<RegistrationPeriodDto>.Failure($"Mã kỳ đăng ký '{code}' đã tồn tại", "PERIOD_CODE_EXISTS");
        }

        var period = new RegistrationPeriod
        {
            Code = code,
            Name = request.Name.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            RegistrationOpen = request.RegistrationOpen,
            RegistrationClose = request.RegistrationClose,
            IsActive = request.IsActive
        };

        await _periodRepository.AddAsync(period, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<RegistrationPeriodDto>.Success(MapToDto(period, 0));
    }

    public async Task<Result<RegistrationPeriodDto>> UpdateAsync(int id, RegistrationPeriodRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(request);
        if (validationError != null)
        {
            return Result<RegistrationPeriodDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var period = await _periodRepository.GetByIdAsync(id, cancellationToken);
        if (period == null)
        {
            return Result<RegistrationPeriodDto>.Failure("Kỳ đăng ký không tồn tại", "PERIOD_NOT_FOUND");
        }

        var code = request.Code.Trim();
        var duplicate = await _periodRepository.FirstOrDefaultAsync(
            p => p.Id != id && p.Code == code, cancellationToken);
        if (duplicate != null)
        {
            return Result<RegistrationPeriodDto>.Failure($"Mã kỳ đăng ký '{code}' đã tồn tại", "PERIOD_CODE_EXISTS");
        }

        period.Code = code;
        period.Name = request.Name.Trim();
        period.StartDate = request.StartDate;
        period.EndDate = request.EndDate;
        period.RegistrationOpen = request.RegistrationOpen;
        period.RegistrationClose = request.RegistrationClose;
        period.IsActive = request.IsActive;

        await _periodRepository.UpdateAsync(period, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var counts = await GetRegistrationCountsAsync(cancellationToken);
        return Result<RegistrationPeriodDto>.Success(MapToDto(period, counts.GetValueOrDefault(period.Id)));
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var period = await _periodRepository.GetByIdAsync(id, cancellationToken);
        if (period == null)
        {
            return Result.Failure("Kỳ đăng ký không tồn tại", "PERIOD_NOT_FOUND");
        }

        var registrations = await _registrationRepository.GetAllAsync(r => r.RegistrationPeriodId == id, cancellationToken);
        if (registrations.Count > 0)
        {
            return Result.Failure($"Không thể xóa: kỳ đăng ký đã có {registrations.Count} đăng ký", "PERIOD_HAS_REGISTRATIONS");
        }

        await _periodRepository.DeleteAsync(period, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private string? GetValidationError(RegistrationPeriodRequest request)
    {
        var result = _validator.Validate(request);
        return result.IsValid ? null : string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
    }

    private async Task<Dictionary<int, int>> GetRegistrationCountsAsync(CancellationToken cancellationToken)
    {
        var registrations = await _registrationRepository.GetAllAsync(cancellationToken);
        return registrations
            .GroupBy(r => r.RegistrationPeriodId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static RegistrationPeriodDto MapToDto(RegistrationPeriod period, int registrationCount) => new()
    {
        Id = period.Id,
        Code = period.Code,
        Name = period.Name,
        StartDate = period.StartDate,
        EndDate = period.EndDate,
        RegistrationOpen = period.RegistrationOpen,
        RegistrationClose = period.RegistrationClose,
        IsActive = period.IsActive,
        RegistrationCount = registrationCount
    };
}
