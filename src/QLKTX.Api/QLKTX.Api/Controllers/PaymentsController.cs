using System.Net;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using QLKTX.Application.Billing.Payments;
using QLKTX.Application.Billing.Services;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/payments")]
[AllowAnonymous]
public class PaymentsController : ControllerBase
{
    private const string PageStyle = """
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; background: #f1f5f9; margin: 0; padding: 24px; }
          .card { max-width: 560px; margin: 40px auto; background: #fff; border-radius: 12px;
                  box-shadow: 0 8px 24px rgba(15,23,42,.12); padding: 28px; }
          h1 { font-size: 20px; margin: 0 0 4px; }
          .muted { color: #64748b; font-size: 13px; margin-bottom: 20px; }
          .badge { display: inline-block; padding: 4px 10px; border-radius: 999px; color: #fff;
                   font-size: 12px; }
          table { width: 100%; border-collapse: collapse; margin: 16px 0; font-size: 14px; }
          td { padding: 8px 0; border-bottom: 1px solid #e2e8f0; }
          td:last-child { text-align: right; font-weight: 600; }
          .btn { border: 0; border-radius: 8px; padding: 10px 18px; font-size: 14px; cursor: pointer; color: #fff; }
          .btn-success { background: #16a34a; }
          .btn-danger { background: #dc2626; margin-left: 8px; }
          .note { margin-top: 18px; }
        </style>
        """;

    private readonly IBillingService _billingService;
    private readonly IRepository<PaymentTransaction> _transactionRepository;
    private readonly PaymentOptions _options;

    public PaymentsController(
        IBillingService billingService,
        IRepository<PaymentTransaction> transactionRepository,
        IOptions<PaymentOptions> options)
    {
        _billingService = billingService;
        _transactionRepository = transactionRepository;
        _options = options.Value;
    }

    [HttpGet("sandbox/{transactionCode}")]
    public async Task<IActionResult> SandboxPage(string transactionCode, CancellationToken cancellationToken = default)
    {
        if (!_options.SandboxEnabled)
        {
            return NotFound();
        }

        var transaction = await _transactionRepository.FirstOrDefaultAsync(
            t => t.TransactionCode == transactionCode, cancellationToken);

        if (transaction == null)
        {
            return NotFound();
        }

        var invoiceResult = await _billingService.GetByIdAsync(transaction.InvoiceId, cancellationToken);
        if (!invoiceResult.IsSuccess)
        {
            return NotFound();
        }

        var invoice = invoiceResult.Value!;
        var pending = transaction.Status == PaymentTransactionStatus.Pending;
        var statusColor = transaction.Status switch
        {
            PaymentTransactionStatus.Pending => "#b45309",
            PaymentTransactionStatus.Succeeded => "#15803d",
            _ => "#b91c1c"
        };

        var actions = new StringBuilder();
        if (pending)
        {
            var actionUrl = $"/api/payments/sandbox/{Encode(transactionCode)}/complete";
            actions.AppendLine($"<form method=\"post\" action=\"{actionUrl}\" style=\"display:inline\">");
            actions.AppendLine("<input type=\"hidden\" name=\"success\" value=\"true\" />");
            actions.AppendLine("<button type=\"submit\" class=\"btn btn-success\">Thanh toán thành công</button>");
            actions.AppendLine("</form>");
            actions.AppendLine($"<form method=\"post\" action=\"{actionUrl}\" style=\"display:inline\">");
            actions.AppendLine("<input type=\"hidden\" name=\"success\" value=\"false\" />");
            actions.AppendLine("<button type=\"submit\" class=\"btn btn-danger\">Hủy giao dịch</button>");
            actions.AppendLine("</form>");
        }
        else
        {
            actions.AppendLine("<p>Giao dịch đã kết thúc. Bạn có thể đóng trang này.</p>");
        }

        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"vi\"><head><meta charset=\"utf-8\" />");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
        html.AppendLine("<title>Cổng thanh toán sandbox</title>");
        html.AppendLine(PageStyle);
        html.AppendLine("</head><body><div class=\"card\">");
        html.AppendLine("<h1>Cổng thanh toán mô phỏng (Sandbox)</h1>");
        html.AppendLine("<div class=\"muted\">Chế độ thử nghiệm nội bộ - không phát sinh giao dịch thật.</div>");
        html.AppendLine("<table>");
        html.AppendLine($"<tr><td>Hóa đơn</td><td>{Encode(invoice.InvoiceCode)}</td></tr>");
        html.AppendLine($"<tr><td>Sinh viên</td><td>{Encode(invoice.StudentName)}</td></tr>");
        html.AppendLine($"<tr><td>Loại phí</td><td>{Encode(invoice.InvoiceTypeName)}</td></tr>");
        html.AppendLine($"<tr><td>Số tiền</td><td>{invoice.RemainingAmount:N0} VNĐ</td></tr>");
        html.AppendLine($"<tr><td>Phương thức</td><td>{Encode(transaction.PaymentMethod)}</td></tr>");
        html.AppendLine($"<tr><td>Mã giao dịch</td><td>{Encode(transaction.TransactionCode)}</td></tr>");
        html.AppendLine($"<tr><td>Trạng thái</td><td><span class=\"badge\" style=\"background:{statusColor}\">" +
                        $"{Encode(transaction.Status.ToDisplayName())}</span></td></tr>");
        html.AppendLine("</table>");
        html.AppendLine($"<div class=\"note\">{actions}</div>");
        html.AppendLine("</div></body></html>");

        return Content(html.ToString(), "text/html; charset=utf-8");
    }

    [HttpPost("sandbox/{transactionCode}/complete")]
    public async Task<IActionResult> Complete(
        string transactionCode, [FromForm] bool success, CancellationToken cancellationToken = default)
    {
        if (!_options.SandboxEnabled)
        {
            return NotFound();
        }

        var result = await _billingService.CompleteSandboxPaymentAsync(transactionCode, success, cancellationToken);
        if (!result.IsSuccess)
        {
            return Content(
                BuildResultPage(false, null, result.Error ?? "Không thể xử lý giao dịch"),
                "text/html; charset=utf-8");
        }

        var completion = result.Value!;
        var message = success
            ? $"Đã thanh toán hóa đơn {completion.InvoiceCode} với số tiền {completion.Amount:N0} VNĐ. " +
              $"Trạng thái hóa đơn: {completion.Status.ToDisplayName()}."
            : $"Giao dịch {completion.TransactionCode} đã bị hủy.";

        var redirect = IsSafeReturnUrl(completion.ReturnUrl) ? completion.ReturnUrl : null;
        return Content(BuildResultPage(success, redirect, message), "text/html; charset=utf-8");
    }

    private static bool IsSafeReturnUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
           (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string BuildResultPage(bool success, string? redirectUrl, string message)
    {
        var color = success ? "#15803d" : "#b91c1c";
        var title = success ? "Thanh toán thành công" : "Giao dịch không thành công";

        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"vi\"><head><meta charset=\"utf-8\" />");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
        html.AppendLine($"<title>{title}</title>");
        html.AppendLine("<style>");
        html.AppendLine("body { font-family: 'Segoe UI', Arial, sans-serif; background: #f1f5f9; margin: 0; padding: 24px; }");
        html.AppendLine(".card { max-width: 560px; margin: 60px auto; background: #fff; border-radius: 12px;");
        html.AppendLine("box-shadow: 0 8px 24px rgba(15,23,42,.12); padding: 32px; text-align: center; }");
        html.AppendLine($"h1 {{ color: {color}; font-size: 22px; }}");
        html.AppendLine(".muted { color: #64748b; font-size: 14px; }");
        html.AppendLine("</style></head><body><div class=\"card\">");
        html.AppendLine($"<h1>{title}</h1>");
        html.AppendLine($"<p>{Encode(message)}</p>");

        if (redirectUrl != null)
        {
            html.AppendLine("<p class=\"muted\">Đang chuyển về trang trước sau 3 giây...</p>");
            html.AppendLine("<script>setTimeout(function () { window.location.href = '");
            html.AppendLine(EscapeJsString(redirectUrl));
            html.AppendLine("'; }, 3000);</script>");
            html.AppendLine($"<p><a href=\"{Encode(redirectUrl)}\">Quay lại ngay</a></p>");
        }

        html.AppendLine("</div></body></html>");
        return html.ToString();
    }

    private static string EscapeJsString(string value)
        => value.Replace("\\", "\\\\").Replace("'", "\\'").Replace("<", "\\x3C");
}
