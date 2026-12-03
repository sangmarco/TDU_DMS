using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Notifications.Services;
using QLKTX.Application.Registrations.Services;
using QLKTX.Application.Registrations.Validators;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;
using QLKTX.Infrastructure.Repositories;

namespace QLKTX.UnitTests.Registrations;

internal sealed class FakeNotificationDispatcher : INotificationDispatcher
{
    public List<(int UserId, string Title, NotificationType Type)> Sent { get; } = new();

    public Task SendAsync(int userId, string title, string message, NotificationType type,
        int? referenceId = null, string? referenceType = null, CancellationToken cancellationToken = default)
    {
        Sent.Add((userId, title, type));
        return Task.CompletedTask;
    }
}

internal sealed class RegistrationTestHarness : IDisposable
{
    public ApplicationDbContext Db { get; }
    public RegistrationService Registrations { get; }
    public RegistrationPeriodService Periods { get; }
    public FakeNotificationDispatcher Notifications { get; } = new();

    public RegistrationTestHarness()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-registration-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        var registrationRepository = new EfRepository<Registration>(Db);
        var periodRepository = new EfRepository<RegistrationPeriod>(Db);
        var roomRepository = new EfRepository<Room>(Db);
        var areaRepository = new EfRepository<Area>(Db);
        var roomTypeRepository = new EfRepository<RoomType>(Db);
        var userRepository = new EfRepository<User>(Db);
        var unitOfWork = new UnitOfWork(Db);

        Periods = new RegistrationPeriodService(
            periodRepository, registrationRepository, unitOfWork, new RegistrationPeriodRequestValidator());

        Registrations = new RegistrationService(
            registrationRepository, periodRepository, roomRepository, areaRepository, roomTypeRepository,
            userRepository, unitOfWork, Notifications,
            new RegisterForRoomRequestValidator(), new ReviewRegistrationRequestValidator());
    }

    public async Task<Area> SeedAreaAsync(string code = "A", int sortOrder = 0)
    {
        var area = new Area { Code = code, Name = $"Khu {code}", IsActive = true, SortOrder = sortOrder };
        Db.Areas.Add(area);
        await Db.SaveChangesAsync();
        return area;
    }

    public async Task<Room> SeedRoomAsync(
        int areaId,
        string roomNumber = "A-101",
        int floor = 1,
        int roomTypeId = 2,
        int capacity = 2,
        int occupancy = 0,
        RoomStatus status = RoomStatus.Available)
    {
        var room = new Room
        {
            AreaId = areaId,
            RoomTypeId = roomTypeId,
            RoomNumber = roomNumber,
            Floor = floor,
            Capacity = capacity,
            CurrentOccupancy = occupancy,
            Status = status
        };
        Db.Rooms.Add(room);
        await Db.SaveChangesAsync();
        return room;
    }

    public async Task<User> SeedStudentAsync(string fullName = "Nguyễn Văn A", string email = "sv-a@qlktx.local")
    {
        var student = new User
        {
            UserName = email,
            Email = email,
            PasswordHash = "hash",
            FullName = fullName,
            RoleId = 3,
            StudentCode = "SV001",
            IsActive = true
        };
        Db.Users.Add(student);
        await Db.SaveChangesAsync();
        return student;
    }

    public async Task<RegistrationPeriod> SeedPeriodAsync(
        DateTime? open = null, DateTime? close = null, bool isActive = true, string code = "HK1")
    {
        var now = DateTime.UtcNow;
        var period = new RegistrationPeriod
        {
            Code = code,
            Name = $"Kỳ {code}",
            StartDate = now.AddDays(10),
            EndDate = now.AddMonths(5),
            RegistrationOpen = open ?? now.AddDays(-1),
            RegistrationClose = close ?? now.AddDays(7),
            IsActive = isActive
        };
        Db.RegistrationPeriods.Add(period);
        await Db.SaveChangesAsync();
        return period;
    }

    public async Task<Registration> SeedRegistrationAsync(
        int studentId, int periodId, RegistrationStatus status, int? assignedRoomId = null)
    {
        var registration = new Registration
        {
            StudentId = studentId,
            RegistrationPeriodId = periodId,
            Status = status,
            AssignedRoomId = assignedRoomId
        };
        Db.Registrations.Add(registration);
        await Db.SaveChangesAsync();
        return registration;
    }

    public void Dispose() => Db.Dispose();
}
