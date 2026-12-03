using FluentValidation;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Rooms.Services;

public interface IRoomService
{
    Task<PagedResult<RoomDto>> GetPagedAsync(RoomFilterRequest filter, CancellationToken cancellationToken = default);
    Task<Result<RoomDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<RoomDto>> CreateAsync(RoomRequest request, CancellationToken cancellationToken = default);
    Task<Result<RoomDto>> UpdateAsync(int id, RoomRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<RoomDto>> ChangeStatusAsync(int id, RoomStatus status, CancellationToken cancellationToken = default);
    Task<OccupancySummaryDto> GetOccupancySummaryAsync(CancellationToken cancellationToken = default);
}

public class RoomService : IRoomService
{
    private readonly IRepository<Room> _roomRepository;
    private readonly IRepository<Area> _areaRepository;
    private readonly IRepository<RoomType> _roomTypeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<RoomRequest> _validator;

    public RoomService(
        IRepository<Room> roomRepository,
        IRepository<Area> areaRepository,
        IRepository<RoomType> roomTypeRepository,
        IUnitOfWork unitOfWork,
        IValidator<RoomRequest> validator)
    {
        _roomRepository = roomRepository;
        _areaRepository = areaRepository;
        _roomTypeRepository = roomTypeRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<PagedResult<RoomDto>> GetPagedAsync(RoomFilterRequest filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var specification = new RoomListSpecification(filter);
        var (rooms, totalCount) = await _roomRepository.GetPagedAsync(specification, page, pageSize, cancellationToken);

        return new PagedResult<RoomDto>(
            rooms.Select(MapToDto).ToList(),
            totalCount,
            page,
            pageSize);
    }

    public async Task<Result<RoomDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var room = await FindRoomAsync(id, cancellationToken);
        return room == null
            ? Result<RoomDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND")
            : Result<RoomDto>.Success(MapToDto(room));
    }

    public async Task<Result<RoomDto>> CreateAsync(RoomRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidationHelper.GetError(_validator, request);
        if (validationError != null)
        {
            return Result<RoomDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var area = await _areaRepository.GetByIdAsync(request.AreaId, cancellationToken);
        if (area == null)
        {
            return Result<RoomDto>.Failure("Khu nhà không tồn tại", "AREA_NOT_FOUND");
        }

        var roomType = await _roomTypeRepository.GetByIdAsync(request.RoomTypeId, cancellationToken);
        if (roomType == null)
        {
            return Result<RoomDto>.Failure("Loại phòng không tồn tại", "ROOM_TYPE_NOT_FOUND");
        }

        var roomNumber = request.RoomNumber.Trim();
        var duplicate = await _roomRepository.FirstOrDefaultAsync(
            r => r.AreaId == request.AreaId && r.RoomNumber == roomNumber, cancellationToken);
        if (duplicate != null)
        {
            return Result<RoomDto>.Failure($"Số phòng '{roomNumber}' đã tồn tại trong khu nhà này", "ROOM_NUMBER_EXISTS");
        }

        var room = new Room
        {
            AreaId = request.AreaId,
            RoomTypeId = request.RoomTypeId,
            RoomNumber = roomNumber,
            Floor = request.Floor,
            Capacity = request.Capacity ?? roomType.Capacity,
            CurrentOccupancy = 0,
            Status = RoomStatus.Available,
            PricePerMonth = request.PricePerMonth,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim()
        };

        await _roomRepository.AddAsync(room, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<RoomDto>.Success(MapToDto(room, area, roomType));
    }

    public async Task<Result<RoomDto>> UpdateAsync(int id, RoomRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidationHelper.GetError(_validator, request);
        if (validationError != null)
        {
            return Result<RoomDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var room = await FindRoomAsync(id, cancellationToken);
        if (room == null)
        {
            return Result<RoomDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
        }

        var area = await _areaRepository.GetByIdAsync(request.AreaId, cancellationToken);
        if (area == null)
        {
            return Result<RoomDto>.Failure("Khu nhà không tồn tại", "AREA_NOT_FOUND");
        }

        var roomType = await _roomTypeRepository.GetByIdAsync(request.RoomTypeId, cancellationToken);
        if (roomType == null)
        {
            return Result<RoomDto>.Failure("Loại phòng không tồn tại", "ROOM_TYPE_NOT_FOUND");
        }

        var roomNumber = request.RoomNumber.Trim();
        var duplicate = await _roomRepository.FirstOrDefaultAsync(
            r => r.Id != id && r.AreaId == request.AreaId && r.RoomNumber == roomNumber, cancellationToken);
        if (duplicate != null)
        {
            return Result<RoomDto>.Failure($"Số phòng '{roomNumber}' đã tồn tại trong khu nhà này", "ROOM_NUMBER_EXISTS");
        }

        var capacity = request.Capacity ?? roomType.Capacity;
        if (capacity < room.CurrentOccupancy)
        {
            return Result<RoomDto>.Failure(
                $"Sức chứa không thể nhỏ hơn số sinh viên đang ở ({room.CurrentOccupancy})",
                "CAPACITY_BELOW_OCCUPANCY");
        }

        room.AreaId = request.AreaId;
        room.RoomTypeId = request.RoomTypeId;
        room.RoomNumber = roomNumber;
        room.Floor = request.Floor;
        room.Capacity = capacity;
        room.PricePerMonth = request.PricePerMonth;
        room.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        await _roomRepository.UpdateAsync(room, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<RoomDto>.Success(MapToDto(room, area, roomType));
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var room = await FindRoomAsync(id, cancellationToken);
        if (room == null)
        {
            return Result.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
        }

        if (room.CurrentOccupancy > 0)
        {
            return Result.Failure("Không thể xóa: phòng đang có sinh viên ở", "ROOM_OCCUPIED");
        }

        await _roomRepository.DeleteAsync(room, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<RoomDto>> ChangeStatusAsync(int id, RoomStatus status, CancellationToken cancellationToken = default)
    {
        var room = await FindRoomAsync(id, cancellationToken);
        if (room == null)
        {
            return Result<RoomDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
        }

        if (!RoomStatusTransitions.CanTransition(room.Status, status))
        {
            return Result<RoomDto>.Failure(
                $"Không thể chuyển trạng thái từ '{room.Status.ToDisplayName()}' sang '{status.ToDisplayName()}'",
                "INVALID_STATUS_TRANSITION");
        }

        if (room.Status == status)
        {
            return Result<RoomDto>.Success(MapToDto(room));
        }

        if (room.CurrentOccupancy > 0)
        {
            return status switch
            {
                RoomStatus.Available => Result<RoomDto>.Failure(
                    "Phòng còn sinh viên đang ở, không thể chuyển sang Trống", "ROOM_OCCUPIED"),
                RoomStatus.Maintenance => Result<RoomDto>.Failure(
                    "Phòng còn sinh viên đang ở, không thể chuyển sang Bảo trì", "ROOM_OCCUPIED"),
                RoomStatus.Locked => Result<RoomDto>.Failure(
                    "Phòng còn sinh viên đang ở, không thể khóa", "ROOM_OCCUPIED"),
                _ => Result<RoomDto>.Failure("Trạng thái không hợp lệ", "INVALID_STATUS")
            };
        }

        if (status == RoomStatus.Occupied)
        {
            return Result<RoomDto>.Failure(
                "Phòng chưa có sinh viên, không thể chuyển sang Đang ở", "ROOM_EMPTY");
        }

        room.Status = status;
        await _roomRepository.UpdateAsync(room, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<RoomDto>.Success(MapToDto(room));
    }

    public async Task<OccupancySummaryDto> GetOccupancySummaryAsync(CancellationToken cancellationToken = default)
    {
        var rooms = await _roomRepository.GetAllAsync(cancellationToken);

        return new OccupancySummaryDto
        {
            TotalRooms = rooms.Count,
            Available = rooms.Count(r => r.Status == RoomStatus.Available),
            Occupied = rooms.Count(r => r.Status == RoomStatus.Occupied),
            Maintenance = rooms.Count(r => r.Status == RoomStatus.Maintenance),
            Locked = rooms.Count(r => r.Status == RoomStatus.Locked),
            TotalCapacity = rooms.Sum(r => r.Capacity),
            TotalOccupancy = rooms.Sum(r => r.CurrentOccupancy)
        };
    }

    private async Task<Room?> FindRoomAsync(int id, CancellationToken cancellationToken)
    {
        var rooms = await _roomRepository.GetAllAsync(new RoomByIdSpecification(id), cancellationToken);
        return rooms.FirstOrDefault();
    }

    private static RoomDto MapToDto(Room room)
        => MapToDto(room, room.Area, room.RoomType);

    private static RoomDto MapToDto(Room room, Area area, RoomType roomType) => new()
    {
        Id = room.Id,
        AreaId = room.AreaId,
        AreaCode = area.Code,
        AreaName = area.Name,
        RoomTypeId = room.RoomTypeId,
        RoomTypeName = roomType.Name,
        RoomNumber = room.RoomNumber,
        Floor = room.Floor,
        Capacity = room.Capacity,
        CurrentOccupancy = room.CurrentOccupancy,
        Status = room.Status,
        PricePerMonth = room.PricePerMonth,
        Description = room.Description
    };

    private sealed class RoomListSpecification : BaseSpecification<Room>
    {
        public RoomListSpecification(RoomFilterRequest filter)
        {
            var term = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim();

            AddCriteria(r =>
                (filter.AreaId == null || r.AreaId == filter.AreaId) &&
                (filter.RoomTypeId == null || r.RoomTypeId == filter.RoomTypeId) &&
                (filter.Status == null || r.Status == filter.Status) &&
                (term == null ||
                 r.RoomNumber.Contains(term) ||
                 r.Area.Code.Contains(term) ||
                 r.Area.Name.Contains(term)));

            AddInclude(r => r.Area);
            AddInclude(r => r.RoomType);
            ApplyOrderBy(r => r.Area.Code);
        }
    }

    private sealed class RoomByIdSpecification : BaseSpecification<Room>
    {
        public RoomByIdSpecification(int id)
        {
            AddCriteria(r => r.Id == id);
            AddInclude(r => r.Area);
            AddInclude(r => r.RoomType);
        }
    }
}
