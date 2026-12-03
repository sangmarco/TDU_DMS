namespace QLKTX.Models.Entities;

public class InvoiceType : BaseEntity
{
    public string Code { get; set; } = null!;           // ROOM_FEE, ELECTRICITY, WATER, INTERNET, SERVICE, PENALTY, DEPOSIT
    public string Name { get; set; } = null!;           // Phí phòng, Tiền điện, Tiền nước...
    public string Unit { get; set; } = null!;           // Tháng, kWh, m³, Lần
    public decimal DefaultPrice { get; set; } = 0;      // Giá mặc định (nếu cố định)
    public bool IsRecurring { get; set; } = false;      // Tự động tạo hàng kỳ
    public int SortOrder { get; set; } = 0;

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public class Invoice : BaseEntity
{
    public string InvoiceCode { get; set; } = null!;    // INV-2024-00001
    public int StudentId { get; set; }
    public int? RoomId { get; set; }
    public int? ContractId { get; set; }
    public int InvoiceTypeId { get; set; }
    public int? RegistrationPeriodId { get; set; }
    public string BillingMonth { get; set; } = null!;   // 2024-01 (YYYY-MM)
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; } = 0;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? PaymentMethod { get; set; }          // Cash, BankTransfer, VNPAY, MoMo, QRCode
    public string? TransactionId { get; set; }          // Mã giao dịch ngân hàng/VNPAY
    public string? Notes { get; set; }
    public int? CreatedBy { get; set; }

    // Navigation
    public virtual User Student { get; set; } = null!;
    public virtual Room? Room { get; set; }
    public virtual Contract? Contract { get; set; }
    public virtual InvoiceType InvoiceType { get; set; } = null!;
    public virtual RegistrationPeriod? RegistrationPeriod { get; set; }
    public virtual User? Creator { get; set; }
    public virtual ICollection<InvoiceDetail> Details { get; set; } = new List<InvoiceDetail>();
}

public class InvoiceDetail : BaseEntity
{
    public int InvoiceId { get; set; }
    public string Description { get; set; } = null!;    // Chỉ số cũ, chỉ số mới, đơn giá
    public decimal Quantity { get; set; }               // Số lượng (kWh, m³)
    public decimal UnitPrice { get; set; }              // Đơn giá
    public decimal Amount { get; set; }                 // Thành tiền
    public decimal? OldIndex { get; set; }              // Chỉ số cũ (điện/nước)
    public decimal? NewIndex { get; set; }              // Chỉ số mới
    public DateTime RecordedAt { get; set; }
    public int? RecordedBy { get; set; }

    public virtual Invoice Invoice { get; set; } = null!;
    public virtual User? Recorder { get; set; }
}

public enum InvoiceStatus
{
    Unpaid = 1,       // Chưa thanh toán
    Partial = 2,      // Thanh toán một phần
    Paid = 3,         // Đã thanh toán
    Overdue = 4,      // Quá hạn
    Cancelled = 5     // Hủy
}