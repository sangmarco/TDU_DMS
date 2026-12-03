using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class PaymentTransaction : BaseEntity
{
    public int InvoiceId { get; set; }
    public string TransactionCode { get; set; } = null!;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public PaymentTransactionStatus Status { get; set; } = PaymentTransactionStatus.Pending;
    public string? PaymentUrl { get; set; }
    public string? ReturnUrl { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ProviderResponse { get; set; }

    public virtual Invoice Invoice { get; set; } = null!;
}

public enum PaymentTransactionStatus
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4
}

public static class PaymentTransactionStatusExtensions
{
    public static string ToDisplayName(this PaymentTransactionStatus status) => status switch
    {
        PaymentTransactionStatus.Pending => "Đang chờ",
        PaymentTransactionStatus.Succeeded => "Thành công",
        PaymentTransactionStatus.Failed => "Thất bại",
        PaymentTransactionStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };
}
