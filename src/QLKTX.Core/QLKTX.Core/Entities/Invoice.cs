using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class InvoiceType : BaseEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Unit { get; set; } = null!;
    public decimal DefaultPrice { get; set; } = 0;
    public bool IsRecurring { get; set; } = false;
    public int SortOrder { get; set; } = 0;

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public class Invoice : BaseEntity
{
    public string InvoiceCode { get; set; } = null!;
    public int StudentId { get; set; }
    public int? RoomId { get; set; }
    public int? ContractId { get; set; }
    public int InvoiceTypeId { get; set; }
    public int? RegistrationPeriodId { get; set; }
    public string BillingMonth { get; set; } = null!;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; } = 0;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public string? Notes { get; set; }

    public virtual User Student { get; set; } = null!;
    public virtual Room? Room { get; set; }
    public virtual Contract? Contract { get; set; }
    public virtual InvoiceType InvoiceType { get; set; } = null!;
    public virtual RegistrationPeriod? RegistrationPeriod { get; set; }
    public virtual User? Creator { get; set; }
    public virtual ICollection<InvoiceDetail> Details { get; set; } = new List<InvoiceDetail>();
    public virtual ICollection<PaymentTransaction> Transactions { get; set; } = new List<PaymentTransaction>();
}

public class InvoiceDetail : BaseEntity
{
    public int InvoiceId { get; set; }
    public string Description { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public decimal? OldIndex { get; set; }
    public decimal? NewIndex { get; set; }
    public DateTime RecordedAt { get; set; }
    public int? RecordedBy { get; set; }

    public virtual Invoice Invoice { get; set; } = null!;
    public virtual User? Recorder { get; set; }
}

public enum InvoiceStatus
{
    Unpaid = 1,
    Partial = 2,
    Paid = 3,
    Overdue = 4,
    Cancelled = 5
}

public static class InvoiceStatusExtensions
{
    public static string ToDisplayName(this InvoiceStatus status) => status switch
    {
        InvoiceStatus.Unpaid => "Chưa thanh toán",
        InvoiceStatus.Partial => "Thanh toán một phần",
        InvoiceStatus.Paid => "Đã thanh toán",
        InvoiceStatus.Overdue => "Quá hạn",
        InvoiceStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };

    public static bool IsPayable(this InvoiceStatus status)
        => status is InvoiceStatus.Unpaid or InvoiceStatus.Partial or InvoiceStatus.Overdue;
}