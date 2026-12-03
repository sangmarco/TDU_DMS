using Microsoft.EntityFrameworkCore;
using QLKTX.Models.Entities;

namespace QLKTX.Data.Repositories;

public class RoomTypeRepository : Repository<RoomType>, IRoomTypeRepository
{
    public RoomTypeRepository(ApplicationDbContext context) : base(context) { }

    public async Task<RoomType?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(rt => rt.Code == code, cancellationToken);
    }

    public async Task<IReadOnlyList<RoomType>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(rt => rt.IsActive).OrderBy(rt => rt.SortOrder).ThenBy(rt => rt.Name).ToListAsync(cancellationToken);
    }

    public async Task<bool> IsCodeUniqueAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(rt => rt.Code == code);
        if (excludeId.HasValue)
            query = query.Where(rt => rt.Id != excludeId.Value);
        return !await query.AnyAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<RoomType> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? search, bool? isActive, string? sortBy, bool sortDesc,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(rt => rt.Code.ToLower().Contains(term) || rt.Name.ToLower().Contains(term));
        }

        if (isActive.HasValue)
            query = query.Where(rt => rt.IsActive == isActive.Value);

        // Sorting
        query = (sortBy?.ToLower(), sortDesc) switch
        {
            ("code", false) => query.OrderBy(rt => rt.Code),
            ("code", true) => query.OrderByDescending(rt => rt.Code),
            ("name", false) => query.OrderBy(rt => rt.Name),
            ("name", true) => query.OrderByDescending(rt => rt.Name),
            ("capacity", false) => query.OrderBy(rt => rt.Capacity),
            ("capacity", true) => query.OrderByDescending(rt => rt.Capacity),
            ("baseprice", false) => query.OrderBy(rt => rt.BasePrice),
            ("baseprice", true) => query.OrderByDescending(rt => rt.BasePrice),
            ("createdat", false) => query.OrderBy(rt => rt.CreatedAt),
            ("createdat", true) => query.OrderByDescending(rt => rt.CreatedAt),
            _ => query.OrderBy(rt => rt.SortOrder).ThenBy(rt => rt.Name)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}