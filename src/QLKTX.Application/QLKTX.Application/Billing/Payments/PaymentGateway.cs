using Microsoft.Extensions.Options;

namespace QLKTX.Application.Billing.Payments;

public class PaymentOptions
{
    public const string SectionName = "Payments";

    public bool SandboxEnabled { get; set; } = true;
    public string SandboxPath { get; set; } = "/api/payments/sandbox";
}

public class PaymentInitRequest
{
    public int InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = null!;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public string? ReturnUrl { get; set; }
}

public class PaymentInitResult
{
    public string TransactionCode { get; set; } = null!;
    public string PaymentUrl { get; set; } = null!;
}

public interface IPaymentGateway
{
    string Name { get; }

    Task<PaymentInitResult> InitiateAsync(PaymentInitRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Cổng thanh toán mô phỏng dùng cho môi trường phát triển.
/// Thay thế bằng implementation VNPAY/MoMo thật mà không đổi nghiệp vụ.
/// </summary>
public class SandboxPaymentGateway : IPaymentGateway
{
    private readonly PaymentOptions _options;

    public SandboxPaymentGateway(IOptions<PaymentOptions> options)
    {
        _options = options.Value;
    }

    public string Name => "Sandbox";

    public Task<PaymentInitResult> InitiateAsync(PaymentInitRequest request, CancellationToken cancellationToken = default)
    {
        if (!_options.SandboxEnabled)
        {
            throw new InvalidOperationException("Cổng thanh toán sandbox đang tắt");
        }

        var transactionCode = $"SB{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}";
        var basePath = _options.SandboxPath.TrimEnd('/');

        return Task.FromResult(new PaymentInitResult
        {
            TransactionCode = transactionCode,
            PaymentUrl = $"{basePath}/{transactionCode}?invoiceId={request.InvoiceId}"
        });
    }
}
