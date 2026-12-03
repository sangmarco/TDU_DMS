using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QLKTX.Application.Billing.Payments;
using QLKTX.Application.Billing.Services;
using QLKTX.Application.Billing.Validators;
using QLKTX.Application.Notifications.Services;
using QLKTX.Core.Entities;
using QLKTX.Infrastructure.Data;
using QLKTX.Infrastructure.Repositories;

namespace QLKTX.UnitTests.Billing;

internal sealed class FakeBillingNotificationDispatcher : INotificationDispatcher
{
    public List<(int UserId, string Title, NotificationType Type)> Sent { get; } = new();

    public Task SendAsync(int userId, string title, string message, NotificationType type,
        int? referenceId = null, string? referenceType = null, CancellationToken cancellationToken = default)
    {
        Sent.Add((userId, title, type));
        return Task.CompletedTask;
    }
}

internal sealed class BillingTestHarness : IDisposable
{
    public ApplicationDbContext Db { get; }
    public BillingService Billing { get; }
    public FakeBillingNotificationDispatcher Notifications { get; } = new();

    public BillingTestHarness()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"qlktx-billing-tests-{Guid.NewGuid():N}")
            .Options;

        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();

        var invoiceRepository = new EfRepository<Invoice>(Db);
        var invoiceDetailRepository = new EfRepository<InvoiceDetail>(Db);
        var invoiceTypeRepository = new EfRepository<InvoiceType>(Db);
        var transactionRepository = new EfRepository<PaymentTransaction>(Db);
        var contractRepository = new EfRepository<Contract>(Db);
        var userRepository = new EfRepository<User>(Db);
        var roomRepository = new EfRepository<Room>(Db);
        var unitOfWork = new UnitOfWork(Db);

        var paymentOptions = Options.Create(new PaymentOptions { SandboxEnabled = true });
        var gateway = new SandboxPaymentGateway(paymentOptions);

        Billing = new BillingService(
            invoiceRepository, invoiceDetailRepository, invoiceTypeRepository, transactionRepository,
            contractRepository, userRepository, roomRepository, unitOfWork, Notifications,
            gateway, paymentOptions,
            new CreateInvoiceValidator(), new RecordMeterValidator(), new PayInvoiceValidator(),
            new ConfirmPaymentValidator(), new GenerateMonthlyValidator());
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

    public async Task<RegistrationPeriod> SeedPeriodAsync(DateTime? start = null, DateTime? end = null)
    {
        var now = DateTime.UtcNow;
        var period = new RegistrationPeriod
        {
            Code = $"P{Guid.NewGuid().ToString("N")[..6]}",
            Name = "Kỳ 2026",
            StartDate = (start ?? now.Date.AddDays(-30)).Date,
            EndDate = (end ?? now.Date.AddMonths(8)).Date,
            RegistrationOpen = now.AddDays(-60),
            RegistrationClose = now.AddDays(-1),
            IsActive = true
        };
        Db.RegistrationPeriods.Add(period);
        await Db.SaveChangesAsync();
        return period;
    }

    public async Task<Area> SeedAreaAsync()
    {
        var area = new Area { Code = $"A{Guid.NewGuid().ToString("N")[..4]}", Name = "Khu A", IsActive = true };
        Db.Areas.Add(area);
        await Db.SaveChangesAsync();
        return area;
    }

    public async Task<RoomType> SeedRoomTypeAsync()
    {
        var roomType = new RoomType
        {
            Code = $"T{Guid.NewGuid().ToString("N")[..4]}",
            Name = "Phòng đôi",
            Capacity = 2,
            BasePrice = 1_000_000,
            IsActive = true
        };
        Db.RoomTypes.Add(roomType);
        await Db.SaveChangesAsync();
        return roomType;
    }

    public async Task<Room> SeedRoomAsync(int areaId, int roomTypeId, string? roomNumber = null)
    {
        var room = new Room
        {
            AreaId = areaId,
            RoomTypeId = roomTypeId,
            RoomNumber = roomNumber ?? $"R{Guid.NewGuid().ToString("N")[..4]}",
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
        int studentId,
        int roomId,
        int periodId,
        DateTime start,
        DateTime end,
        decimal monthlyRent = 1_000_000,
        ContractStatus status = ContractStatus.Active)
    {
        var contract = new Contract
        {
            ContractCode = $"HD{Guid.NewGuid().ToString("N")[..8]}",
            RegistrationId = 1,
            StudentId = studentId,
            RoomId = roomId,
            RegistrationPeriodId = periodId,
            StartDate = start.Date,
            EndDate = end.Date,
            MonthlyRent = monthlyRent,
            Status = status
        };
        Db.Contracts.Add(contract);
        await Db.SaveChangesAsync();
        return contract;
    }

    public async Task<Invoice> SeedInvoiceAsync(
        int studentId,
        int invoiceTypeId,
        decimal amount,
        DateTime dueDate,
        InvoiceStatus status = InvoiceStatus.Unpaid,
        decimal paidAmount = 0,
        int? contractId = null)
    {
        var invoice = new Invoice
        {
            InvoiceCode = $"IT{Guid.NewGuid().ToString("N")[..8]}",
            StudentId = studentId,
            InvoiceTypeId = invoiceTypeId,
            BillingMonth = dueDate.ToString("yyyy-MM"),
            Amount = amount,
            PaidAmount = paidAmount,
            Status = status,
            DueDate = dueDate.Date,
            ContractId = contractId
        };
        Db.Invoices.Add(invoice);
        await Db.SaveChangesAsync();
        return invoice;
    }

    public int TypeId(string code) => Db.InvoiceTypes.Single(t => t.Code == code).Id;

    public void Dispose() => Db.Dispose();
}
