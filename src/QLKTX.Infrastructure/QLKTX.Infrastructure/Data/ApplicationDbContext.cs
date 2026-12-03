using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using QLKTX.Core.Common.Entities;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    private static readonly System.Text.Json.JsonSerializerOptions AuditJsonOptions = new();

    private readonly IAuditContext? _auditContext;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IAuditContext? auditContext = null) : base(options)
    {
        _auditContext = auditContext;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomDevice> RoomDevices => Set<RoomDevice>();
    public DbSet<RegistrationPeriod> RegistrationPeriods => Set<RegistrationPeriod>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<InvoiceType> InvoiceTypes => Set<InvoiceType>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceDetail> InvoiceDetails => Set<InvoiceDetail>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<MaintenanceUpdate> MaintenanceUpdates => Set<MaintenanceUpdate>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<SystemConfig> SystemConfigs => Set<SystemConfig>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Global query filter for soft delete
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDelete).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, "IsDeleted");
                var falseValue = Expression.Constant(false);
                var equal = Expression.Equal(property, falseValue);
                var lambda = Expression.Lambda(equal, parameter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }

        // Apply configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Seed data
        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        var utcNow = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Roles
        modelBuilder.Entity<Role>().HasData(
            new Role { Id = 1, Name = "Admin", Description = "Quản trị viên hệ thống", CreatedAt = utcNow },
            new Role { Id = 2, Name = "BQL_KTX", Description = "Ban quản lý ký túc xá", CreatedAt = utcNow },
            new Role { Id = 3, Name = "SinhVien", Description = "Sinh viên", CreatedAt = utcNow }
        );

        // RoomTypes
        modelBuilder.Entity<RoomType>().HasData(
            new RoomType { Id = 1, Code = "SINGLE", Name = "Phòng đơn", Capacity = 1, BasePrice = 1500000, Description = "Phòng 1 người, điều hòa, wifi", IsActive = true, CreatedAt = utcNow },
            new RoomType { Id = 2, Code = "DOUBLE", Name = "Phòng đôi", Capacity = 2, BasePrice = 1000000, Description = "Phòng 2 người, điều hòa, wifi", IsActive = true, CreatedAt = utcNow },
            new RoomType { Id = 3, Code = "QUAD", Name = "Phòng 4 người", Capacity = 4, BasePrice = 700000, Description = "Phòng 4 người, điều hòa, wifi", IsActive = true, CreatedAt = utcNow },
            new RoomType { Id = 4, Code = "VIP", Name = "Phòng VIP", Capacity = 2, BasePrice = 2500000, Description = "Phòng cao cấp, điều hòa, tủ lạnh, wifi, vệ sinh riêng", IsActive = true, CreatedAt = utcNow }
        );

        // InvoiceTypes
        modelBuilder.Entity<InvoiceType>().HasData(
            new InvoiceType { Id = 1, Code = "ROOM_FEE", Name = "Phí thuê phòng", Unit = "Tháng", DefaultPrice = 0, IsRecurring = true, SortOrder = 1, CreatedAt = utcNow },
            new InvoiceType { Id = 2, Code = "ELECTRICITY", Name = "Tiền điện", Unit = "kWh", DefaultPrice = 3500, IsRecurring = true, SortOrder = 2, CreatedAt = utcNow },
            new InvoiceType { Id = 3, Code = "WATER", Name = "Tiền nước", Unit = "m³", DefaultPrice = 15000, IsRecurring = true, SortOrder = 3, CreatedAt = utcNow },
            new InvoiceType { Id = 4, Code = "INTERNET", Name = "Phí Internet", Unit = "Tháng", DefaultPrice = 100000, IsRecurring = true, SortOrder = 4, CreatedAt = utcNow },
            new InvoiceType { Id = 5, Code = "SERVICE", Name = "Phí dịch vụ", Unit = "Tháng", DefaultPrice = 50000, IsRecurring = true, SortOrder = 5, CreatedAt = utcNow },
            new InvoiceType { Id = 6, Code = "PENALTY", Name = "Phạt vi phạm", Unit = "Lần", DefaultPrice = 0, IsRecurring = false, SortOrder = 6, CreatedAt = utcNow },
            new InvoiceType { Id = 7, Code = "DEPOSIT", Name = "Tiền đặt cọc", Unit = "Lần", DefaultPrice = 0, IsRecurring = false, SortOrder = 7, CreatedAt = utcNow }
        );
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var auditPlan = PrepareChanges();

        var result = await base.SaveChangesAsync(cancellationToken);

        if (PatchGeneratedIds(auditPlan) > 0)
        {
            result += await base.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    public override int SaveChanges()
    {
        var auditPlan = PrepareChanges();

        var result = base.SaveChanges();

        if (PatchGeneratedIds(auditPlan) > 0)
        {
            result += base.SaveChanges();
        }

        return result;
    }

    private List<(AuditLog Log, EntityEntry? CreatedEntry)> PrepareChanges()
    {
        // Auto-set UpdatedAt
        var entries = ChangeTracker.Entries<IAuditable>()
            .Where(e => e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        // Handle soft delete
        var deletedEntries = ChangeTracker.Entries<ISoftDelete>()
            .Where(e => e.State == EntityState.Deleted)
            .ToList();

        foreach (var entry in deletedEntries)
        {
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAt = DateTime.UtcNow;
        }

        return AddAuditEntries(deletedEntries.Select(e => e.Entity).ToHashSet());
    }

    private List<(AuditLog Log, EntityEntry? CreatedEntry)> AddAuditEntries(HashSet<ISoftDelete> softDeleted)
    {
        var plan = new List<(AuditLog, EntityEntry?)>();

        var changed = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in changed)
        {
            if (entry.Entity is not BaseEntity entity || entry.Entity is AuditLog)
            {
                continue;
            }

            var action = entry.State == EntityState.Added
                ? "Create"
                : entry.State == EntityState.Deleted || softDeleted.Contains(entity)
                    ? "Delete"
                    : "Update";

            var log = new AuditLog
            {
                UserId = _auditContext?.UserId,
                Action = action,
                EntityType = entry.Metadata.ClrType.Name,
                // Create: Id thật chỉ có sau khi lưu -> vá ở PatchGeneratedIds
                EntityId = action == "Create" ? null : entity.Id,
                IpAddress = Truncate(_auditContext?.IpAddress, 64),
                UserAgent = Truncate(_auditContext?.UserAgent, 256)
            };

            // Giá trị Create được tuần tự hóa sau khi lưu để có Id thật
            var sensitive = entry.Entity is User or UserToken;
            if (!sensitive && action == "Update")
            {
                log.OldValues = Truncate(SerializeValues(entry, current: false, changedOnly: true), 4000);
                log.NewValues = Truncate(SerializeValues(entry, current: true, changedOnly: true), 4000);
            }

            AuditLogs.Add(log);
            plan.Add((log, action == "Create" ? entry : null));
        }

        return plan;
    }

    private static int PatchGeneratedIds(List<(AuditLog Log, EntityEntry? CreatedEntry)> auditPlan)
    {
        var patched = 0;
        foreach (var (log, createdEntry) in auditPlan)
        {
            if (createdEntry == null)
            {
                continue;
            }

            if (createdEntry.Property("Id").CurrentValue is int id && id != 0)
            {
                log.EntityId = id;
                patched++;
            }

            // Không ghi giá trị của entity chứa bí mật (mật khẩu, token hash)
            if (createdEntry.Entity is not User and not UserToken)
            {
                log.NewValues = Truncate(SerializeValues(createdEntry, current: true, changedOnly: false), 4000);
            }
        }

        return patched;
    }

    private static string SerializeValues(EntityEntry entry, bool current, bool changedOnly)
    {
        var values = entry.Properties
            .Where(p => !changedOnly || p.IsModified)
            .ToDictionary(
                p => p.Metadata.Name,
                p => current ? p.CurrentValue : p.OriginalValue);

        return System.Text.Json.JsonSerializer.Serialize(values, AuditJsonOptions);
    }

    private static string? Truncate(string? value, int maxLength)
        => value == null || value.Length <= maxLength ? value : value[..maxLength];
}