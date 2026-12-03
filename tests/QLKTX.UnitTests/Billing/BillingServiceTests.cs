using QLKTX.Application.Billing.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Billing;

public class BillingServiceTests
{
    private static string CurrentMonth => DateTime.UtcNow.ToString("yyyy-MM");

    [Fact]
    public async Task GenerateMonthly_CreatesRecurringInvoices_AndIsIdempotent()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var period = await harness.SeedPeriodAsync();
        var area = await harness.SeedAreaAsync();
        var roomType = await harness.SeedRoomTypeAsync();
        var room = await harness.SeedRoomAsync(area.Id, roomType.Id);
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        await harness.SeedContractAsync(student.Id, room.Id, period.Id,
            monthStart, monthStart.AddMonths(3), 1_000_000);

        var first = await harness.Billing.GenerateMonthlyAsync(new GenerateMonthlyRequest(), 1);

        Assert.True(first.IsSuccess);
        Assert.Equal(5, first.Value!.InvoicesCreated);
        Assert.Equal(1_150_000, first.Value.TotalAmount);
        Assert.Single(harness.Notifications.Sent);
        Assert.Equal(NotificationType.InvoiceDue, harness.Notifications.Sent[0].Type);

        var invoices = harness.Db.Invoices.OrderBy(i => i.InvoiceTypeId).ToList();
        Assert.Equal(5, invoices.Count);
        Assert.Equal(1_000_000, invoices.Single(i => i.InvoiceTypeId == harness.TypeId("ROOM_FEE")).Amount);
        Assert.Equal(0, invoices.Single(i => i.InvoiceTypeId == harness.TypeId("ELECTRICITY")).Amount);
        Assert.Equal(0, invoices.Single(i => i.InvoiceTypeId == harness.TypeId("WATER")).Amount);

        var second = await harness.Billing.GenerateMonthlyAsync(new GenerateMonthlyRequest(), 1);

        Assert.True(second.IsSuccess);
        Assert.Equal(0, second.Value!.InvoicesCreated);
        Assert.Equal(5, harness.Db.Invoices.Count());
    }

    [Fact]
    public async Task GenerateMonthly_SkipsRoomFee_WhenInvoiceAlreadyExists()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var period = await harness.SeedPeriodAsync();
        var area = await harness.SeedAreaAsync();
        var roomType = await harness.SeedRoomTypeAsync();
        var room = await harness.SeedRoomAsync(area.Id, roomType.Id);
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var contract = await harness.SeedContractAsync(student.Id, room.Id, period.Id,
            monthStart, monthStart.AddMonths(3));

        var created = await harness.Billing.CreateAsync(new CreateInvoiceRequest
        {
            StudentId = student.Id,
            ContractId = contract.Id,
            InvoiceTypeId = harness.TypeId("ROOM_FEE"),
            BillingMonth = CurrentMonth,
            Amount = 1_000_000,
            DueDate = DateTime.UtcNow.AddDays(7)
        }, 1);

        Assert.True(created.IsSuccess);

        var result = await harness.Billing.GenerateMonthlyAsync(new GenerateMonthlyRequest(), 1);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.Value!.InvoicesCreated);
        Assert.Equal(1, harness.Db.Invoices.Count(i => i.InvoiceTypeId == harness.TypeId("ROOM_FEE")));
    }

    [Fact]
    public async Task GenerateMonthly_MarksPastDueInvoicesOverdue()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("ROOM_FEE"), 500_000,
            DateTime.UtcNow.Date.AddDays(-3));

        var result = await harness.Billing.GenerateMonthlyAsync(new GenerateMonthlyRequest(), 1);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.OverdueMarked);
        Assert.Equal(InvoiceStatus.Overdue, harness.Db.Invoices.Single(i => i.Id == invoice.Id).Status);
    }

    [Fact]
    public async Task Create_RejectsDuplicateInvoiceForSameContractTypeAndMonth()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var period = await harness.SeedPeriodAsync();
        var area = await harness.SeedAreaAsync();
        var roomType = await harness.SeedRoomTypeAsync();
        var room = await harness.SeedRoomAsync(area.Id, roomType.Id);
        var contract = await harness.SeedContractAsync(student.Id, room.Id, period.Id,
            DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddMonths(3));

        var request = new CreateInvoiceRequest
        {
            StudentId = student.Id,
            ContractId = contract.Id,
            InvoiceTypeId = harness.TypeId("ROOM_FEE"),
            BillingMonth = CurrentMonth,
            Amount = 1_000_000,
            DueDate = DateTime.UtcNow.AddDays(7)
        };

        Assert.True((await harness.Billing.CreateAsync(request, 1)).IsSuccess);

        var duplicate = await harness.Billing.CreateAsync(request, 1);

        Assert.False(duplicate.IsSuccess);
        Assert.Equal("INVOICE_EXISTS", duplicate.ErrorCode);
    }

    [Fact]
    public async Task Create_AllowsZeroAmountOnlyForMeterTypes()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();

        var meterInvoice = await harness.Billing.CreateAsync(new CreateInvoiceRequest
        {
            StudentId = student.Id,
            InvoiceTypeId = harness.TypeId("ELECTRICITY"),
            BillingMonth = CurrentMonth,
            Amount = 0,
            DueDate = DateTime.UtcNow.AddDays(7)
        }, 1);

        Assert.True(meterInvoice.IsSuccess);

        var penaltyInvoice = await harness.Billing.CreateAsync(new CreateInvoiceRequest
        {
            StudentId = student.Id,
            InvoiceTypeId = harness.TypeId("PENALTY"),
            BillingMonth = CurrentMonth,
            Amount = 0,
            DueDate = DateTime.UtcNow.AddDays(7)
        }, 1);

        Assert.False(penaltyInvoice.IsSuccess);
        Assert.Equal("INVALID_AMOUNT", penaltyInvoice.ErrorCode);
    }

    [Fact]
    public async Task RecordMeter_ComputesAmountAndCreatesDetail()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("WATER"), 0,
            DateTime.UtcNow.AddDays(5));

        var result = await harness.Billing.RecordMeterAsync(invoice.Id, new RecordMeterRequest
        {
            OldIndex = 100,
            NewIndex = 112.5m
        }, 1);

        Assert.True(result.IsSuccess);
        Assert.Equal(187_500m, result.Value!.Amount);
        Assert.Single(result.Value.Details);
        Assert.Equal(12.5m, result.Value.Details[0].Quantity);
        Assert.Equal(15_000m, result.Value.Details[0].UnitPrice);
    }

    [Fact]
    public async Task RecordMeter_RejectsNewIndexLowerThanOldIndex()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("ELECTRICITY"), 0,
            DateTime.UtcNow.AddDays(5));

        var result = await harness.Billing.RecordMeterAsync(invoice.Id, new RecordMeterRequest
        {
            OldIndex = 500,
            NewIndex = 450
        }, 1);

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Pay_CreatesPendingSandboxTransaction()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("ROOM_FEE"), 800_000,
            DateTime.UtcNow.AddDays(5));

        var result = await harness.Billing.PayAsync(invoice.Id, student.Id, false, new PayInvoiceRequest
        {
            PaymentMethod = "VNPAY",
            ReturnUrl = "http://localhost:5173/invoices?paid=1"
        });

        Assert.True(result.IsSuccess);
        Assert.StartsWith("/api/payments/sandbox/", result.Value!.PaymentUrl);
        Assert.Equal(800_000, result.Value.Amount);

        var transaction = harness.Db.PaymentTransactions.Single();
        Assert.Equal(PaymentTransactionStatus.Pending, transaction.Status);
        Assert.Equal(result.Value.TransactionCode, transaction.TransactionCode);
        Assert.Equal(InvoiceStatus.Unpaid, harness.Db.Invoices.Single(i => i.Id == invoice.Id).Status);
    }

    [Fact]
    public async Task CompleteSandbox_SuccessMarksInvoicePaidAndNotifies()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("ROOM_FEE"), 800_000,
            DateTime.UtcNow.AddDays(5));

        var pay = await harness.Billing.PayAsync(invoice.Id, student.Id, false,
            new PayInvoiceRequest { PaymentMethod = "MoMo" });
        Assert.True(pay.IsSuccess);

        var completion = await harness.Billing.CompleteSandboxPaymentAsync(pay.Value!.TransactionCode, true);

        Assert.True(completion.IsSuccess);
        Assert.True(completion.Value!.Success);
        Assert.Equal(InvoiceStatus.Paid, completion.Value.Status);

        var saved = harness.Db.Invoices.Single(i => i.Id == invoice.Id);
        Assert.Equal(800_000, saved.PaidAmount);
        Assert.Equal(InvoiceStatus.Paid, saved.Status);
        Assert.Equal("MoMo", saved.PaymentMethod);
        Assert.Equal(pay.Value.TransactionCode, saved.TransactionId);

        var transaction = harness.Db.PaymentTransactions.Single();
        Assert.Equal(PaymentTransactionStatus.Succeeded, transaction.Status);
        Assert.Contains(harness.Notifications.Sent, n => n.Type == NotificationType.InvoicePaid);
    }

    [Fact]
    public async Task CompleteSandbox_CancelledLeavesInvoiceUnpaid()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("INTERNET"), 100_000,
            DateTime.UtcNow.AddDays(5));

        var pay = await harness.Billing.PayAsync(invoice.Id, student.Id, false,
            new PayInvoiceRequest { PaymentMethod = "VNPAY" });
        Assert.True(pay.IsSuccess);

        var completion = await harness.Billing.CompleteSandboxPaymentAsync(pay.Value!.TransactionCode, false);

        Assert.True(completion.IsSuccess);
        Assert.False(completion.Value!.Success);

        var saved = harness.Db.Invoices.Single(i => i.Id == invoice.Id);
        Assert.Equal(InvoiceStatus.Unpaid, saved.Status);
        Assert.Equal(0, saved.PaidAmount);
        Assert.Equal(PaymentTransactionStatus.Cancelled,
            harness.Db.PaymentTransactions.Single().Status);

        var again = await harness.Billing.CompleteSandboxPaymentAsync(pay.Value.TransactionCode, true);
        Assert.False(again.IsSuccess);
        Assert.Equal("TRANSACTION_COMPLETED", again.ErrorCode);
    }

    [Fact]
    public async Task ConfirmPayment_PartialThenFull_UpdatesStatus()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("SERVICE"), 200_000,
            DateTime.UtcNow.AddDays(5));

        var partial = await harness.Billing.ConfirmPaymentAsync(invoice.Id, new ConfirmPaymentRequest
        {
            Amount = 50_000,
            PaymentMethod = "Cash"
        }, 1);

        Assert.True(partial.IsSuccess);
        Assert.Equal(InvoiceStatus.Partial, partial.Value!.Status);
        Assert.Equal(50_000, partial.Value.PaidAmount);

        var full = await harness.Billing.ConfirmPaymentAsync(invoice.Id, new ConfirmPaymentRequest
        {
            Amount = 150_000,
            PaymentMethod = "BankTransfer"
        }, 1);

        Assert.True(full.IsSuccess);
        Assert.Equal(InvoiceStatus.Paid, full.Value!.Status);
        Assert.Equal(200_000, full.Value.PaidAmount);

        var overpay = await harness.Billing.ConfirmPaymentAsync(invoice.Id, new ConfirmPaymentRequest
        {
            Amount = 10_000,
            PaymentMethod = "Cash"
        }, 1);

        Assert.False(overpay.IsSuccess);
        Assert.Equal("INVALID_STATUS", overpay.ErrorCode);
    }

    [Fact]
    public async Task Cancel_RejectsPaidInvoice_AndWorksForUnpaid()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var unpaid = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("PENALTY"), 50_000,
            DateTime.UtcNow.AddDays(5));
        var paid = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("PENALTY"), 50_000,
            DateTime.UtcNow.AddDays(5), InvoiceStatus.Paid, 50_000);

        var cancelled = await harness.Billing.CancelAsync(unpaid.Id, "Tạo nhầm", 1);
        Assert.True(cancelled.IsSuccess);
        Assert.Equal(InvoiceStatus.Cancelled, cancelled.Value!.Status);

        var rejected = await harness.Billing.CancelAsync(paid.Id, "Thử hủy", 1);
        Assert.False(rejected.IsSuccess);
        Assert.Equal("INVOICE_HAS_PAYMENT", rejected.ErrorCode);
    }

    [Fact]
    public async Task Pay_RejectsInvoiceOfAnotherStudent()
    {
        using var harness = new BillingTestHarness();
        var owner = await harness.SeedStudentAsync("Chủ hóa đơn");
        var other = await harness.SeedStudentAsync("Sinh viên khác");
        var invoice = await harness.SeedInvoiceAsync(owner.Id, harness.TypeId("ROOM_FEE"), 500_000,
            DateTime.UtcNow.AddDays(5));

        var result = await harness.Billing.PayAsync(invoice.Id, other.Id, false,
            new PayInvoiceRequest { PaymentMethod = "VNPAY" });

        Assert.False(result.IsSuccess);
        Assert.Equal("FORBIDDEN", result.ErrorCode);
        Assert.Empty(harness.Db.PaymentTransactions);
    }

    [Fact]
    public async Task Statistics_AggregatesBilledCollectedAndOutstanding()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var roomFee = harness.TypeId("ROOM_FEE");

        await harness.SeedInvoiceAsync(student.Id, roomFee, 100_000, DateTime.UtcNow.AddDays(5));
        await harness.SeedInvoiceAsync(student.Id, roomFee, 200_000, DateTime.UtcNow.AddDays(5),
            InvoiceStatus.Paid, 200_000);
        await harness.SeedInvoiceAsync(student.Id, roomFee, 300_000, DateTime.UtcNow.AddDays(5),
            InvoiceStatus.Cancelled);

        var stats = await harness.Billing.GetStatisticsAsync(null, null);

        Assert.Equal(2, stats.TotalInvoices);
        Assert.Equal(300_000, stats.TotalBilled);
        Assert.Equal(200_000, stats.TotalCollected);
        Assert.Equal(100_000, stats.TotalOutstanding);
        Assert.Equal(1, stats.UnpaidCount);
        Assert.Equal(1, stats.PaidCount);
    }

    [Fact]
    public async Task GetMy_ReturnsOnlyOwnInvoices()
    {
        using var harness = new BillingTestHarness();
        var studentA = await harness.SeedStudentAsync("Sinh viên A");
        var studentB = await harness.SeedStudentAsync("Sinh viên B");
        var roomFee = harness.TypeId("ROOM_FEE");

        await harness.SeedInvoiceAsync(studentA.Id, roomFee, 100_000, DateTime.UtcNow.AddDays(5));
        await harness.SeedInvoiceAsync(studentB.Id, roomFee, 200_000, DateTime.UtcNow.AddDays(5));

        var myInvoices = await harness.Billing.GetMyAsync(studentA.Id, new InvoiceFilterRequest());

        Assert.Single(myInvoices.Items);
        Assert.Equal(studentA.Id, myInvoices.Items[0].StudentId);
    }

    [Fact]
    public async Task Pay_RejectsMeterInvoiceWithoutReading()
    {
        using var harness = new BillingTestHarness();
        var student = await harness.SeedStudentAsync();
        var invoice = await harness.SeedInvoiceAsync(student.Id, harness.TypeId("ELECTRICITY"), 0,
            DateTime.UtcNow.AddDays(5));

        var result = await harness.Billing.PayAsync(invoice.Id, student.Id, false,
            new PayInvoiceRequest { PaymentMethod = "VNPAY" });

        Assert.False(result.IsSuccess);
        Assert.Equal("INVOICE_NOT_PAYABLE", result.ErrorCode);
    }
}
