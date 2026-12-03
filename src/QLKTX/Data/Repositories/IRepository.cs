using QLKTX.Models.Entities;

namespace QLKTX.Data.Repositories;

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(T entity, CancellationToken cancellationToken = default);
    Task DeleteAsync(T entity, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
}

public interface IRoomTypeRepository : IRepository<RoomType>
{
    Task<RoomType?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomType>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<bool> IsCodeUniqueAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<RoomType> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? search, bool? isActive, string? sortBy, bool sortDesc,
        CancellationToken cancellationToken = default);
}

public interface IRoomRepository : IRepository<Room>
{
    Task<Room?> GetByNumberAsync(string roomNumber, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Room>> GetByAreaAsync(int areaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Room>> GetAvailableAsync(int? areaId, int? roomTypeId, int? floor, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Room> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, int? areaId, int? roomTypeId, RoomStatus? status, int? floor, string? search,
        string? sortBy, bool sortDesc, CancellationToken cancellationToken = default);
    Task<int> GetOccupancyCountAsync(int areaId, CancellationToken cancellationToken = default);
    Task<Dictionary<int, int>> GetOccupancyByRoomTypeAsync(int areaId, CancellationToken cancellationToken = default);
}