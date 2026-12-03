using System.ComponentModel.DataAnnotations;
using QLKTX.Application.Common.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Billing.DTOs;

public class InvoiceTypeDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Unit { get; set; } = null!;
    public decimal DefaultPrice { get; set; }
    public bool IsRecurring { get; set; }
    public int SortOrder { get; set; }
}

public class InvoiceDto
{
    public int Id { get; set; }
    public string InvoiceCode { get; set; } = null!;
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public string? StudentCode { get; set; }
    public string StudentEmail { get; set; } = null!;
    public string? StudentClassName { get; set; }
    public int? RoomId { get; set; }
    public string? RoomNumber { get; set; }
    public string? AreaName { get; set; }
    public int? ContractId { get; set; }
    public string? ContractCode { get; set; }
    public int InvoiceTypeId { get; set; }
    public string InvoiceTypeCode { get; set; } = null!;
    public string InvoiceTypeName { get; set; } = null!;
    public string InvoiceTypeUnit { get; set; } = null!;
    public int? RegistrationPeriodId { get; set; }
    public string? PeriodName { get; set; }
    public string BillingMonth { get; set; } = null!;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount => Amount - PaidAmount;
    public InvoiceStatus Status { get; set; }
    public bool IsOverdue { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? PaymentMethod { get; set; }
    public string? TransactionId { get; set; }
    public string? Notes { get; set; }
    public bool HasMeterReading { get; set; }
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<InvoiceDetailDto> Details { get; set; } = new List<InvoiceDetailDto>();
    public IReadOnlyList<PaymentTransactionDto> Transactions { get; set; } = new List<PaymentTransactionDto>();
}

public class InvoiceDetailDto
{
    public int Id { get; set; }
    public string Description { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public decimal? OldIndex { get; set; }
    public decimal? NewIndex { get; set; }
    public DateTime RecordedAt { get; set; }
    public string? RecordedByName { get; set; }
}

public class PaymentTransactionDto
{
    public int Id { get; set; }
    public string TransactionCode { get; set; } = null!;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public PaymentTransactionStatus Status { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class InvoiceFilterRequest : PagedRequest
{
    public int? StudentId { get; set; }
    public int? RoomId { get; set; }
    public int? InvoiceTypeId { get; set; }
    public InvoiceStatus? Status { get; set; }
    public int? PeriodId { get; set; }
    public string? BillingMonth { get; set; }
    public bool OverdueOnly { get; set; }
}

public class CreateInvoiceRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn sinh viên")]
    public int StudentId { get; set; }

    public int? RoomId { get; set; }
    public int? ContractId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn loại hóa đơn")]
    public int InvoiceTypeId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tháng hóa đơn")]
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Tháng hóa đơn phải có định dạng yyyy-MM")]
    public string BillingMonth { get; set; } = null!;

    [Range(0, 1000000000, ErrorMessage = "Số tiền không hợp lệ")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn hạn thanh toán")]
    public DateTime DueDate { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự")]
    public string? Notes { get; set; }
}

public class RecordMeterRequest
{
    [Range(0, 100000000, ErrorMessage = "Chỉ số cũ không hợp lệ")]
    public decimal OldIndex { get; set; }

    [Range(0, 100000000, ErrorMessage = "Chỉ số mới không hợp lệ")]
    public decimal NewIndex { get; set; }

    [Range(0.01, 10000000, ErrorMessage = "Đơn giá không hợp lệ")]
    public decimal? UnitPrice { get; set; }
}

public class PayInvoiceRequest
{
    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
    [RegularExpression("^(VNPAY|MoMo|BankTransfer|QRCode)$", ErrorMessage = "Phương thức thanh toán không hợp lệ")]
    public string PaymentMethod { get; set; } = null!;

    public string? ReturnUrl { get; set; }
}

public class ConfirmPaymentRequest
{
    [Range(0.01, 1000000000, ErrorMessage = "Số tiền thanh toán không hợp lệ")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
    [RegularExpression("^(Cash|BankTransfer|VNPAY|MoMo|QRCode)$", ErrorMessage = "Phương thức thanh toán không hợp lệ")]
    public string PaymentMethod { get; set; } = null!;

    [MaxLength(100, ErrorMessage = "Mã giao dịch tối đa 100 ký tự")]
    public string? TransactionId { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự")]
    public string? Notes { get; set; }
}

public class CancelInvoiceRequest
{
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string? Reason { get; set; }
}

public class GenerateMonthlyRequest
{
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Tháng hóa đơn phải có định dạng yyyy-MM")]
    public string? BillingMonth { get; set; }
}

public class GenerateMonthlyResultDto
{
    public string BillingMonth { get; set; } = null!;
    public int InvoicesCreated { get; set; }
    public int StudentsNotified { get; set; }
    public int OverdueMarked { get; set; }
    public decimal TotalAmount { get; set; }
    public IReadOnlyList<string> SkippedContracts { get; set; } = new List<string>();
}

public class PaymentInitDto
{
    public int InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = null!;
    public string TransactionCode { get; set; } = null!;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public string PaymentUrl { get; set; } = null!;
    public string? ReturnUrl { get; set; }
}

public class PaymentCompletionDto
{
    public bool Success { get; set; }
    public int InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = null!;
    public string TransactionCode { get; set; } = null!;
    public InvoiceStatus Status { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public string? ReturnUrl { get; set; }
    public string? Message { get; set; }
}

public class InvoiceStatisticsDto
{
    public string? BillingMonth { get; set; }
    public int? PeriodId { get; set; }
    public int TotalInvoices { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal TotalCollected { get; set; }
    public decimal TotalOutstanding { get; set; }
    public int OverdueCount { get; set; }
    public decimal OverdueAmount { get; set; }
    public int UnpaidCount { get; set; }
    public int PartialCount { get; set; }
    public int PaidCount { get; set; }
    public IReadOnlyList<InvoiceTypeStatisticsDto> ByType { get; set; } = new List<InvoiceTypeStatisticsDto>();
}

public class InvoiceTypeStatisticsDto
{
    public int InvoiceTypeId { get; set; }
    public string InvoiceTypeName { get; set; } = null!;
    public int InvoiceCount { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal TotalCollected { get; set; }
}
