using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Maintenance.Services;
using QLKTX.Application.Maintenance.Validators;
using QLKTX.Application.Notifications.Services;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;
using QLKTX.Infrastructure.Repositories;

namespace QLKTX.UnitTests.Maintenance;

internal sealed class FakeMaintenanceNotificationDispatcher : INotificationDispatcher
{
    public List<(int UserId, string Title, NotificationType Type, int? ReferenceId)> Sent { get; } = new();

    public Task SendAsync(int userId, string title, string message, NotificationType type,
        int? referenceId = null, string? referenceType = null, CancellationToken cancellationToken = default)
    {
        Sent.Add((userId, title, type, referenceId));
        return Task.CompletedTask;
    }
}

internal sealed class MaintenanceTestHarness : IDisposable
{
    public ApplicationDbContext Db { get; }
    public MaintenanceService Maintenance { get; }
    public FakeMaintenanceNotificationDispatcher Notifications { get; } = new();

    public MaintenanceTestHarness()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-maintenance-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        var requestRepository = new EfRepository<MaintenanceRequest>(Db);
        var contractRepository = new EfRepository<Contract>(Db);
        var roomRepository = new EfRepository<Room>(Db);
        var userRepository = new EfRepository<User>(Db);
        var unitOfWork = new UnitOfWork(Db);

        Maintenance = new MaintenanceService(
            requestRepository, contractRepository, roomRepository, userRepository, unitOfWork,
            Notifications,
            new CreateMaintenanceRequestValidator(), new AssignMaintenanceRequestValidator(),
            new UpdateMaintenanceRequestValidator(), new CompleteMaintenanceRequestValidator(),
            new RejectMaintenanceRequestValidator(), new RateMaintenanceRequestValidator());
    }

    public async Task<User> SeedStudentAsync(string fullName = "Nguyễn Văn A")
    {
        var email = $"{Guid.NewGuid():N}@qlktx.local";
        var student = new User
        {
            UserName = email,
            Email = email,
            PasswordHash = "hash",
            FullName = fullName,
            RoleId = 3,
            StudentCode = $"SV{Guid.NewGuid().ToString("N")[..6]}",
            IsActive = true
        };
        Db.Users.Add(student);
        await Db.SaveChangesAsync();
        return student;
    }

    public async Task<User> SeedStaffAsync(string fullName = "Trần Thị B")
    {
        var email = $"{Guid.NewGuid():N}@qlktx.local";
        var staff = new User
        {
            UserName = email,
            Email = email,
            PasswordHash = "hash",
            FullName = fullName,
            RoleId = 2,
            IsActive = true
        };
        Db.Users.Add(staff);
        await Db.SaveChangesAsync();
        return staff;
    }

    public async Task<Room> SeedRoomAsync()
    {
        var area = new Area { Code = $"A{Guid.NewGuid().ToString("N")[..4]}", Name = "Khu A", IsActive = true };
        var roomType = new RoomType
        {
            Code = $"T{Guid.NewGuid().ToString("N")[..4]}",
            Name = "Phòng đôi",
            Capacity = 2,
            BasePrice = 1_000_000,
            IsActive = true
        };
        Db.Areas.Add(area);
        Db.RoomTypes.Add(roomType);
        await Db.SaveChangesAsync();

        var room = new Room
        {
            AreaId = area.Id,
            RoomTypeId = roomType.Id,
            RoomNumber = $"R{Guid.NewGuid().ToString("N")[..4]}",
            Floor = 1,
            Capacity = 2,
            CurrentOccupancy = 1,
            Status = RoomStatus.Occupied,
            PricePerMonth = 1_000_000
        };
        Db.Rooms.Add(room);
        await Db.SaveChangesAsync();
        return room;
    }

    public async Task<Contract> SeedContractAsync(
        int studentId, int roomId, ContractStatus status = ContractStatus.Active)
    {
        var now = DateTime.UtcNow;
        var contract = new Contract
        {
            ContractCode = $"HD{Guid.NewGuid().ToString("N")[..8]}",
            RegistrationId = 1,
            StudentId = studentId,
            RoomId = roomId,
            RegistrationPeriodId = 1,
            StartDate = now.Date.AddDays(-10),
            EndDate = now.Date.AddMonths(6),
            MonthlyRent = 1_000_000,
            Status = status
        };
        Db.Contracts.Add(contract);
        await Db.SaveChangesAsync();
        return contract;
    }

    public void Dispose() => Db.Dispose();
}
