using FluentValidation;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Rooms.Services;

public interface IAreaService
{
    Task<IReadOnlyList<AreaDto>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<PagedResult<AreaDto>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Result<AreaDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<AreaDto>> CreateAsync(AreaRequest request, CancellationToken cancellationToken = default);
    Task<Result<AreaDto>> UpdateAsync(int id, AreaRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class AreaService : IAreaService
{
    private readonly IRepository<Area> _areaRepository;
    private readonly IRepository<Room> _roomRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<AreaRequest> _validator;

    public AreaService(
        IRepository<Area> areaRepository,
        IRepository<Room> roomRepository,
        IUnitOfWork unitOfWork,
        IValidator<AreaRequest> validator)
    {
        _areaRepository = areaRepository;
        _roomRepository = roomRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<AreaDto>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var areas = await _areaRepository.GetAllAsync(cancellationToken);
        var roomCounts = await GetRoomCountsAsync(cancellationToken);

        return areas
            .Where(a => includeInactive || a.IsActive)
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Code)
            .Select(a => MapToDto(a, roomCounts.GetValueOrDefault(a.Id)))
            .ToList();
    }

    public async Task<PagedResult<AreaDto>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var areas = await _areaRepository.GetAllAsync(cancellationToken);
        var roomCounts = await GetRoomCountsAsync(cancellationToken);

        var filtered = areas.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(a =>
                a.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Code)
            .ToList();

        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => MapToDto(a, roomCounts.GetValueOrDefault(a.Id)))
            .ToList();

        return new PagedResult<AreaDto>(items, ordered.Count, page, pageSize);
    }

    public async Task<Result<AreaDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var area = await _areaRepository.GetByIdAsync(id, cancellationToken);
        if (area == null)
        {
            return Result<AreaDto>.Failure("Khu nhà không tồn tại", "AREA_NOT_FOUND");
        }

        var roomCounts = await GetRoomCountsAsync(cancellationToken);
        return Result<AreaDto>.Success(MapToDto(area, roomCounts.GetValueOrDefault(area.Id)));
    }

    public async Task<Result<AreaDto>> CreateAsync(AreaRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidationHelper.GetError(_validator, request);
        if (validationError != null)
        {
            return Result<AreaDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var code = request.Code.Trim();
        var existing = await _areaRepository.FirstOrDefaultAsync(a => a.Code == code, cancellationToken);
        if (existing != null)
        {
            return Result<AreaDto>.Failure($"Mã khu nhà '{code}' đã tồn tại", "AREA_CODE_EXISTS");
        }

        var area = new Area
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = request.IsActive,
            SortOrder = request.SortOrder
        };

        await _areaRepository.AddAsync(area, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AreaDto>.Success(MapToDto(area, 0));
    }

    public async Task<Result<AreaDto>> UpdateAsync(int id, AreaRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidationHelper.GetError(_validator, request);
        if (validationError != null)
        {
            return Result<AreaDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var area = await _areaRepository.GetByIdAsync(id, cancellationToken);
        if (area == null)
        {
            return Result<AreaDto>.Failure("Khu nhà không tồn tại", "AREA_NOT_FOUND");
        }

        var code = request.Code.Trim();
        var duplicate = await _areaRepository.FirstOrDefaultAsync(
            a => a.Id != id && a.Code == code, cancellationToken);
        if (duplicate != null)
        {
            return Result<AreaDto>.Failure($"Mã khu nhà '{code}' đã tồn tại", "AREA_CODE_EXISTS");
        }

        area.Code = code;
        area.Name = request.Name.Trim();
        area.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        area.IsActive = request.IsActive;
        area.SortOrder = request.SortOrder;

        await _areaRepository.UpdateAsync(area, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var roomCounts = await GetRoomCountsAsync(cancellationToken);
        return Result<AreaDto>.Success(MapToDto(area, roomCounts.GetValueOrDefault(area.Id)));
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var area = await _areaRepository.GetByIdAsync(id, cancellationToken);
        if (area == null)
        {
            return Result.Failure("Khu nhà không tồn tại", "AREA_NOT_FOUND");
        }

        var rooms = await _roomRepository.GetAllAsync(r => r.AreaId == id, cancellationToken);
        if (rooms.Count > 0)
        {
            return Result.Failure($"Không thể xóa: khu nhà đang có {rooms.Count} phòng", "AREA_HAS_ROOMS");
        }

        await _areaRepository.DeleteAsync(area, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<Dictionary<int, int>> GetRoomCountsAsync(CancellationToken cancellationToken)
    {
        var rooms = await _roomRepository.GetAllAsync(cancellationToken);
        return rooms
            .GroupBy(r => r.AreaId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static AreaDto MapToDto(Area area, int roomCount) => new()
    {
        Id = area.Id,
        Code = area.Code,
        Name = area.Name,
        Description = area.Description,
        ManagerId = area.ManagerId,
        IsActive = area.IsActive,
        SortOrder = area.SortOrder,
        RoomCount = roomCount
    };
}
