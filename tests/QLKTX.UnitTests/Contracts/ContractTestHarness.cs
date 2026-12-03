using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Contracts.Services;
using QLKTX.Application.Contracts.Validators;
using QLKTX.Application.Notifications.Services;
using QLKTX.Application.Registrations.Services;
using QLKTX.Application.Registrations.Validators;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;
using QLKTX.Infrastructure.Repositories;

namespace QLKTX.UnitTests.Contracts;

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

internal sealed class ContractTestHarness : IDisposable
{
    public ApplicationDbContext Db { get; }
    public ContractService Contracts { get; }
    public RegistrationService Registrations { get; }
    public FakeNotificationDispatcher Notifications { get; } = new();

    public ContractTestHarness()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-contract-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        var contractRepository = new EfRepository<Contract>(Db);
        var invoiceRepository = new EfRepository<Invoice>(Db);
        var invoiceTypeRepository = new EfRepository<InvoiceType>(Db);
        var registrationRepository = new EfRepository<Registration>(Db);
        var periodRepository = new EfRepository<RegistrationPeriod>(Db);
        var roomRepository = new EfRepository<Room>(Db);
        var areaRepository = new EfRepository<Area>(Db);
        var roomTypeRepository = new EfRepository<RoomType>(Db);
        var userRepository = new EfRepository<User>(Db);
        var unitOfWork = new UnitOfWork(Db);

        Registrations = new RegistrationService(
            registrationRepository, periodRepository, roomRepository, areaRepository, roomTypeRepository,
            userRepository, unitOfWork, Notifications,
            new RegisterForRoomRequestValidator(), new ReviewRegistrationRequestValidator());

        Contracts = new ContractService(
            contractRepository, invoiceRepository, invoiceTypeRepository, registrationRepository,
            periodRepository, roomRepository, unitOfWork, Notifications, Registrations,
            new CreateContractRequestValidator(), new TerminateContractRequestValidator(),
            new RenewContractRequestValidator());
    }

    public async Task<Area> SeedAreaAsync(string code = "A")
    {
        var area = new Area { Code = code, Name = $"Khu {code}", IsActive = true };
        Db.Areas.Add(area);
        await Db.SaveChangesAsync();
        return area;
    }

    public async Task<RoomType> SeedRoomTypeAsync(decimal basePrice = 1_000_000)
    {
        var roomType = new RoomType
        {
            Code = $"TYPE-{Guid.NewGuid().ToString("N")[..6]}",
            Name = "Phòng đôi",
            Capacity = 2,
            BasePrice = basePrice,
            IsActive = true
        };
        Db.RoomTypes.Add(roomType);
        await Db.SaveChangesAsync();
        return roomType;
    }

    public async Task<Room> SeedRoomAsync(
        int areaId,
        int roomTypeId,
        string roomNumber = "A-101",
        int capacity = 2,
        int occupancy = 0,
        RoomStatus status = RoomStatus.Available,
        decimal? pricePerMonth = null)
    {
        var room = new Room
        {
            AreaId = areaId,
            RoomTypeId = roomTypeId,
            RoomNumber = roomNumber,
            Floor = 1,
            Capacity = capacity,
            CurrentOccupancy = occupancy,
            Status = status,
            PricePerMonth = pricePerMonth
        };
        Db.Rooms.Add(room);
        await Db.SaveChangesAsync();
        return room;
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

    public async Task<User> SeedStaffAsync()
    {
        var email = $"bql-{Guid.NewGuid():N}@qlktx.local";
        var staff = new User
        {
            UserName = email,
            Email = email,
            PasswordHash = "hash",
            FullName = "Cán bộ BQL",
            RoleId = 2,
            IsActive = true
        };
        Db.Users.Add(staff);
        await Db.SaveChangesAsync();
        return staff;
    }

    public async Task<RegistrationPeriod> SeedPeriodAsync(DateTime? start = null, DateTime? end = null, string code = "HK1")
    {
        var now = DateTime.UtcNow;
        var period = new RegistrationPeriod
        {
            Code = $"{code}-{Guid.NewGuid().ToString("N")[..6]}",
            Name = $"Kỳ {code}",
            StartDate = (start ?? now.Date.AddDays(7)).Date,
            EndDate = (end ?? now.Date.AddMonths(6)).Date,
            RegistrationOpen = now.AddDays(-1),
            RegistrationClose = now.AddDays(7),
            IsActive = true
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
