using Microsoft.EntityFrameworkCore;
using QLKTX.Models.Entities;

namespace QLKTX.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    // DbSets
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
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(e => EF.Property<bool>(e, "IsDeleted") == false);
            }
        }

        // Apply configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Seed data
        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        // Roles
        modelBuilder.Entity<Role>().HasData(
            new Role { Id = 1, Name = "Admin", Description = "Quản trị viên hệ thống", CreatedAt = DateTime.UtcNow },
            new Role { Id = 2, Name = "BQL_KTX", Description = "Ban quản lý ký túc xá", CreatedAt = DateTime.UtcNow },
            new Role { Id = 3, Name = "SinhVien", Description = "Sinh viên", CreatedAt = DateTime.UtcNow }
        );

        // RoomTypes
        modelBuilder.Entity<RoomType>().HasData(
            new RoomType { Id = 1, Code = "SINGLE", Name = "Phòng đơn", Capacity = 1, BasePrice = 1500000, Description = "Phòng 1 người, điều hòa, wifi", IsActive = true, CreatedAt = DateTime.UtcNow },
            new RoomType { Id = 2, Code = "DOUBLE", Name = "Phòng đôi", Capacity = 2, BasePrice = 1000000, Description = "Phòng 2 người, điều hòa, wifi", IsActive = true, CreatedAt = DateTime.UtcNow },
            new RoomType { Id = 3, Code = "QUAD", Name = "Phòng 4 người", Capacity = 4, BasePrice = 700000, Description = "Phòng 4 người, điều hòa, wifi", IsActive = true, CreatedAt = DateTime.UtcNow },
            new RoomType { Id = 4, Code = "VIP", Name = "Phòng VIP", Capacity = 2, BasePrice = 2500000, Description = "Phòng cao cấp, điều hòa, tủ lạnh, wifi, vệ sinh riêng", IsActive = true, CreatedAt = DateTime.UtcNow }
        );

        // InvoiceTypes
        modelBuilder.Entity<InvoiceType>().HasData(
            new InvoiceType { Id = 1, Code = "ROOM_FEE", Name = "Phí thuê phòng", Unit = "Tháng", DefaultPrice = 0, IsRecurring = true, SortOrder = 1, CreatedAt = DateTime.UtcNow },
            new InvoiceType { Id = 2, Code = "ELECTRICITY", Name = "Tiền điện", Unit = "kWh", DefaultPrice = 3500, IsRecurring = true, SortOrder = 2, CreatedAt = DateTime.UtcNow },
            new InvoiceType { Id = 3, Code = "WATER", Name = "Tiền nước", Unit = "m³", DefaultPrice = 15000, IsRecurring = true, SortOrder = 3, CreatedAt = DateTime.UtcNow },
            new InvoiceType { Id = 4, Code = "INTERNET", Name = "Phí Internet", Unit = "Tháng", DefaultPrice = 100000, IsRecurring = true, SortOrder = 4, CreatedAt = DateTime.UtcNow },
            new InvoiceType { Id = 5, Code = "SERVICE", Name = "Phí dịch vụ", Unit = "Tháng", DefaultPrice = 50000, IsRecurring = true, SortOrder = 5, CreatedAt = DateTime.UtcNow },
            new InvoiceType { Id = 6, Code = "PENALTY", Name = "Phạt vi phạm", Unit = "Lần", DefaultPrice = 0, IsRecurring = false, SortOrder = 6, CreatedAt = DateTime.UtcNow },
            new InvoiceType { Id = 7, Code = "DEPOSIT", Name = "Tiền đặt cọc", Unit = "Lần", DefaultPrice = 0, IsRecurring = false, SortOrder = 7, CreatedAt = DateTime.UtcNow }
        );
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Auto-set UpdatedAt
        var entries = ChangeTracker.Entries<BaseEntity>()
            .Where(e => e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}