using AutoMapper;
using Microsoft.EntityFrameworkCore;
using QLKTX.Data.DTOs;
using QLKTX.Data.Repositories;
using QLKTX.Models.Entities;

namespace QLKTX.Data.Services;

public interface IRoomTypeService : IService<RoomType, RoomTypeDto, RoomTypeCreateDto, RoomTypeUpdateDto>
{
    Task<Result<IReadOnlyList<RoomTypeSelectDto>>> GetActiveForSelectAsync(CancellationToken cancellationToken = default);
    Task<Result> CheckCodeUniqueAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default);
}

public class RoomTypeService : IRoomTypeService
{
    private readonly IRoomTypeRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<RoomTypeService> _logger;

    public RoomTypeService(IRoomTypeRepository repository, IMapper mapper, ILogger<RoomTypeService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<RoomTypeDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
            return Result<RoomTypeDto>.Failure(Error.NotFound("RoomType", id));

        var dto = _mapper.Map<RoomTypeDto>(entity);
        // Add computed properties
        dto.RoomCount = entity.Rooms?.Count ?? 0;
        dto.OccupiedCount = entity.Rooms?.Count(r => r.Status == RoomStatus.Occupied) ?? 0;

        return Result<RoomTypeDto>.Success(dto);
    }

    public async Task<Result<PagedResult<RoomTypeDto>>> GetPagedAsync(
        int page, int pageSize, string? search = null,
        Dictionary<string, object?>? filters = null,
        string? sortBy = null, bool sortDesc = false,
        CancellationToken cancellationToken = default)
    {
        bool? isActive = filters?.TryGetValue("isActive", out var activeVal) == true && activeVal is bool b ? b : null;

        var (items, totalCount) = await _repository.GetPagedAsync(page, pageSize, search, isActive, sortBy, sortDesc, cancellationToken);

        var dtos = _mapper.Map<List<RoomTypeDto>>(items);

        // Add computed properties
        foreach (var dto in dtos)
        {
            var entity = items.First(e => e.Id == dto.Id);
            dto.RoomCount = entity.Rooms?.Count ?? 0;
            dto.OccupiedCount = entity.Rooms?.Count(r => r.Status == RoomStatus.Occupied) ?? 0;
        }

        return Result<PagedResult<RoomTypeDto>>.Success(new PagedResult<RoomTypeDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<RoomTypeDto>> CreateAsync(RoomTypeCreateDto dto, int createdBy, CancellationToken cancellationToken = default)
    {
        // Check unique code
        var isUnique = await _repository.IsCodeUniqueAsync(dto.Code, cancellationToken: cancellationToken);
        if (!isUnique)
            return Result<RoomTypeDto>.Failure(Error.Conflict($"Mã loại phòng '{dto.Code}' đã tồn tại"));

        var entity = _mapper.Map<RoomType>(dto);
        entity.CreatedBy = createdBy;
        entity.SortOrder = dto.SortOrder;

        await _repository.AddAsync(entity, cancellationToken);
        await _repository.GetByIdAsync(entity.Id, cancellationToken); // Reload for navigation

        _logger.LogInformation("Created RoomType {Code} by User {UserId}", entity.Code, createdBy);

        return Result<RoomTypeDto>.Success(_mapper.Map<RoomTypeDto>(entity));
    }

    public async Task<Result<RoomTypeDto>> UpdateAsync(int id, RoomTypeUpdateDto dto, int updatedBy, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
            return Result<RoomTypeDto>.Failure(Error.NotFound("RoomType", id));

        // Check if name changed and conflicts
        if (dto.Name != null && dto.Name != entity.Name)
        {
            // Name doesn't need to be unique, but we could add validation here
        }

        _mapper.Map(dto, entity);
        entity.UpdatedBy = updatedBy;

        await _repository.UpdateAsync(entity, cancellationToken);

        _logger.LogInformation("Updated RoomType {Id} by User {UserId}", id, updatedBy);

        return Result<RoomTypeDto>.Success(_mapper.Map<RoomTypeDto>(entity));
    }

    public async Task<Result> DeleteAsync(int id, int deletedBy, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
            return Result.Failure(Error.NotFound("RoomType", id));

        // Check if has rooms
        if (entity.Rooms?.Any() == true)
            return Result.Failure(Error.Conflict("Không thể xóa loại phòng đang có phòng. Vui lòng xóa các phòng trước."));

        entity.UpdatedBy = deletedBy;
        await _repository.DeleteAsync(entity, cancellationToken);

        _logger.LogInformation("Deleted RoomType {Id} by User {UserId}", id, deletedBy);

        return Result.Success();
    }

    public async Task<Result> ActivateAsync(int id, bool activate, int updatedBy, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
            return Result.Failure(Error.NotFound("RoomType", id));

        entity.IsActive = activate;
        entity.UpdatedBy = updatedBy;
        await _repository.UpdateAsync(entity, cancellationToken);

        return Result.Success();
    }

    public async Task<Result<IReadOnlyList<RoomTypeSelectDto>>> GetActiveForSelectAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetActiveAsync(cancellationToken);
        var dtos = _mapper.Map<List<RoomTypeSelectDto>>(entities);
        return Result<IReadOnlyList<RoomTypeSelectDto>>.Success(dtos);
    }

    public async Task<Result> CheckCodeUniqueAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var isUnique = await _repository.IsCodeUniqueAsync(code, excludeId, cancellationToken);
        return isUnique ? Result.Success() : Result.Failure(Error.Conflict($"Mã '{code}' đã tồn tại"));
    }
}