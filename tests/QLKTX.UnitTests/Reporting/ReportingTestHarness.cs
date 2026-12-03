using Microsoft.EntityFrameworkCore;
using QLKTX.Application.Reporting.Services;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;
using QLKTX.Infrastructure.Repositories;

namespace QLKTX.UnitTests.Reporting;

internal sealed class ReportingTestHarness : IDisposable
{
    public ApplicationDbContext Db { get; }
    public ReportingService Reporting { get; }

    public ReportingTestHarness()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-reporting-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        Reporting = new ReportingService(
            new EfRepository<Invoice>(Db),
            new EfRepository<Contract>(Db),
            new EfRepository<Room>(Db),
            new EfRepository<Area>(Db),
            new EfRepository<RoomType>(Db),
            new EfRepository<MaintenanceRequest>(Db),
            new EfRepository<User>(Db),
            new ReportExportGenerator());
    }

    public async Task<Area> SeedAreaAsync(string code = "A", string name = "Khu A")
    {
        var area = new Area { Code = code, Name = name, IsActive = true };
        Db.Areas.Add(area);
        await Db.SaveChangesAsync();
        return area;
    }

    public async Task<RoomType> SeedRoomTypeAsync(string code = "T2", string name = "Phòng đôi", int capacity = 2)
    {
        var roomType = new RoomType
        {
            Code = code,
            Name = name,
            Capacity = capacity,
            BasePrice = 1_000_000,
            IsActive = true
        };
        Db.RoomTypes.Add(roomType);
        await Db.SaveChangesAsync();
        return roomType;
    }

    public async Task<Room> SeedRoomAsync(
        int areaId, int roomTypeId, RoomStatus status = RoomStatus.Occupied,
        int capacity = 2, int occupancy = 2, decimal price = 1_000_000)
    {
        var room = new Room
        {
            AreaId = areaId,
            RoomTypeId = roomTypeId,
            RoomNumber = $"R{Guid.NewGuid().ToString("N")[..4]}",
            Floor = 1,
            Capacity = capacity,
            CurrentOccupancy = occupancy,
            Status = status,
            PricePerMonth = price
        };
        Db.Rooms.Add(room);
        await Db.SaveChangesAsync();
        return room;
    }

    public async Task<User> SeedStudentAsync(string fullName = "Nguyễn Văn A", string? className = "CNTT1")
    {
        var email = $"{Guid.NewGuid():N}@qlktx.local";
        var student = new User
        {
            UserName = email,
            Email = email,
            PasswordHash = "hash",
            FullName = fullName,
            ClassName = className,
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
        var email = $"{Guid.NewGuid():N}@qlktx.local";
        var staff = new User
        {
            UserName = email,
            Email = email,
            PasswordHash = "hash",
            FullName = "Trần Thị B",
            RoleId = 2,
            IsActive = true
        };
        Db.Users.Add(staff);
        await Db.SaveChangesAsync();
        return staff;
    }

    public async Task<Invoice> SeedInvoiceAsync(
        int studentId,
        decimal amount,
        string billingMonth,
        InvoiceStatus status = InvoiceStatus.Unpaid,
        decimal paidAmount = 0,
        DateTime? dueDate = null,
        DateTime? paidAt = null,
        int? roomId = null)
    {
        var invoice = new Invoice
        {
            InvoiceCode = $"HD{Guid.NewGuid().ToString("N")[..8]}",
            StudentId = studentId,
            RoomId = roomId,
            InvoiceTypeId = 1,
            BillingMonth = billingMonth,
            Amount = amount,
            PaidAmount = paidAmount,
            Status = status,
            DueDate = dueDate ?? DateTime.UtcNow.Date.AddDays(10),
            PaidAt = paidAt
        };
        Db.Invoices.Add(invoice);
        await Db.SaveChangesAsync();
        return invoice;
    }

    public async Task<Contract> SeedContractAsync(
        int studentId, int roomId, int periodId = 1,
        ContractStatus status = ContractStatus.Active)
    {
        var now = DateTime.UtcNow;
        var contract = new Contract
        {
            ContractCode = $"HD{Guid.NewGuid().ToString("N")[..8]}",
            RegistrationId = 1,
            StudentId = studentId,
            RoomId = roomId,
            RegistrationPeriodId = periodId,
            StartDate = now.Date.AddDays(-30),
            EndDate = now.Date.AddMonths(6),
            MonthlyRent = 1_000_000,
            Status = status
        };
        Db.Contracts.Add(contract);
        await Db.SaveChangesAsync();
        return contract;
    }

    public async Task<MaintenanceRequest> SeedMaintenanceAsync(
        int studentId, int roomId, MaintenanceStatus status = MaintenanceStatus.Submitted,
        MaintenancePriority priority = MaintenancePriority.Normal, DateTime? completedAt = null)
    {
        var request = new MaintenanceRequest
        {
            RequestCode = $"YC{Guid.NewGuid().ToString("N")[..8]}",
            StudentId = studentId,
            RoomId = roomId,
            Title = "Sự cố test",
            Category = "Điện",
            Priority = priority,
            Status = status,
            CompletedAt = completedAt
        };
        Db.MaintenanceRequests.Add(request);
        await Db.SaveChangesAsync();
        return request;
    }

    public void Dispose() => Db.Dispose();
}
