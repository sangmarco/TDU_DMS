using FluentValidation;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Rooms.Services;

public interface IRoomTypeService
{
    Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<PagedResult<RoomTypeDto>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Result<RoomTypeDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<RoomTypeDto>> CreateAsync(RoomTypeRequest request, CancellationToken cancellationToken = default);
    Task<Result<RoomTypeDto>> UpdateAsync(int id, RoomTypeRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class RoomTypeService : IRoomTypeService
{
    private readonly IRepository<RoomType> _roomTypeRepository;
    private readonly IRepository<Room> _roomRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RoomTypeRequest> _validator;

    public RoomTypeService(
        IRepository<RoomType> roomTypeRepository,
        IRepository<Room> roomRepository,
        IUnitOfWork unitOfWork,
        IValidator<RoomTypeRequest> validator)
    {
        _roomTypeRepository = roomTypeRepository;
        _roomRepository = roomRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var roomTypes = await _roomTypeRepository.GetAllAsync(cancellationToken);
        var roomCounts = await GetRoomCountsAsync(cancellationToken);

        return roomTypes
            .Where(t => includeInactive || t.IsActive)
            .OrderBy(t => t.Code)
            .Select(t => MapToDto(t, roomCounts.GetValueOrDefault(t.Id)))
            .ToList();
    }

    public async Task<PagedResult<RoomTypeDto>> GetPagedAsync(string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var roomTypes = await _roomTypeRepository.GetAllAsync(cancellationToken);
        var roomCounts = await GetRoomCountsAsync(cancellationToken);

        var filtered = roomTypes.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(t =>
                t.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered.OrderBy(t => t.Code).ToList();
        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => MapToDto(t, roomCounts.GetValueOrDefault(t.Id)))
            .ToList();

        return new PagedResult<RoomTypeDto>(items, ordered.Count, page, pageSize);
    }

    public async Task<Result<RoomTypeDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var roomType = await _roomTypeRepository.GetByIdAsync(id, cancellationToken);
        if (roomType == null)
        {
            return Result<RoomTypeDto>.Failure("Loại phòng không tồn tại", "ROOM_TYPE_NOT_FOUND");
        }

        var roomCounts = await GetRoomCountsAsync(cancellationToken);
        return Result<RoomTypeDto>.Success(MapToDto(roomType, roomCounts.GetValueOrDefault(roomType.Id)));
    }

    public async Task<Result<RoomTypeDto>> CreateAsync(RoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidationHelper.GetError(_validator, request);
        if (validationError != null)
        {
            return Result<RoomTypeDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var code = request.Code.Trim();
        var existing = await _roomTypeRepository.FirstOrDefaultAsync(t => t.Code == code, cancellationToken);
        if (existing != null)
        {
            return Result<RoomTypeDto>.Failure($"Mã loại phòng '{code}' đã tồn tại", "ROOM_TYPE_CODE_EXISTS");
        }

        var roomType = new RoomType
        {
            Code = code,
            Name = request.Name.Trim(),
            Capacity = request.Capacity,
            BasePrice = request.BasePrice,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = request.IsActive
        };

        await _roomTypeRepository.AddAsync(roomType, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<RoomTypeDto>.Success(MapToDto(roomType, 0));
    }

    public async Task<Result<RoomTypeDto>> UpdateAsync(int id, RoomTypeRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidationHelper.GetError(_validator, request);
        if (validationError != null)
        {
            return Result<RoomTypeDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var roomType = await _roomTypeRepository.GetByIdAsync(id, cancellationToken);
        if (roomType == null)
        {
            return Result<RoomTypeDto>.Failure("Loại phòng không tồn tại", "ROOM_TYPE_NOT_FOUND");
        }

        var code = request.Code.Trim();
        var duplicate = await _roomTypeRepository.FirstOrDefaultAsync(
            t => t.Id != id && t.Code == code, cancellationToken);
        if (duplicate != null)
        {
            return Result<RoomTypeDto>.Failure($"Mã loại phòng '{code}' đã tồn tại", "ROOM_TYPE_CODE_EXISTS");
        }

        roomType.Code = code;
        roomType.Name = request.Name.Trim();
        roomType.Capacity = request.Capacity;
        roomType.BasePrice = request.BasePrice;
        roomType.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        roomType.IsActive = request.IsActive;

        await _roomTypeRepository.UpdateAsync(roomType, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var roomCounts = await GetRoomCountsAsync(cancellationToken);
        return Result<RoomTypeDto>.Success(MapToDto(roomType, roomCounts.GetValueOrDefault(roomType.Id)));
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var roomType = await _roomTypeRepository.GetByIdAsync(id, cancellationToken);
        if (roomType == null)
        {
            return Result.Failure("Loại phòng không tồn tại", "ROOM_TYPE_NOT_FOUND");
        }

        var rooms = await _roomRepository.GetAllAsync(r => r.RoomTypeId == id, cancellationToken);
        if (rooms.Count > 0)
        {
            return Result.Failure($"Không thể xóa: loại phòng đang được dùng bởi {rooms.Count} phòng", "ROOM_TYPE_IN_USE");
        }

        await _roomTypeRepository.DeleteAsync(roomType, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<Dictionary<int, int>> GetRoomCountsAsync(CancellationToken cancellationToken)
    {
        var rooms = await _roomRepository.GetAllAsync(cancellationToken);
        return rooms
            .GroupBy(r => r.RoomTypeId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static RoomTypeDto MapToDto(RoomType roomType, int roomCount) => new()
    {
        Id = roomType.Id,
        Code = roomType.Code,
        Name = roomType.Name,
        Capacity = roomType.Capacity,
        BasePrice = roomType.BasePrice,
        Description = roomType.Description,
        IsActive = roomType.IsActive,
        RoomCount = roomCount
    };
}
