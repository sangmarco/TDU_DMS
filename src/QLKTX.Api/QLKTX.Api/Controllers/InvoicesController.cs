using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Application.Billing.DTOs;
using QLKTX.Application.Billing.Services;
using QLKTX.Application.Common.DTOs;

namespace QLKTX.Api.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly IBillingService _billingService;
    private readonly InvoiceReceiptPdfGenerator _receiptGenerator;

    public InvoicesController(IBillingService billingService, InvoiceReceiptPdfGenerator receiptGenerator)
    {
        _billingService = billingService;
        _receiptGenerator = receiptGenerator;
    }

    [HttpGet]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<PagedResult<InvoiceDto>>> GetAll(
        [FromQuery] InvoiceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        return Ok(await _billingService.GetPagedAsync(filter, cancellationToken));
    }

    [HttpGet("my")]
    public async Task<ActionResult<PagedResult<InvoiceDto>>> GetMy(
        [FromQuery] InvoiceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        return Ok(await _billingService.GetMyAsync(GetUserId(), filter, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Result<InvoiceDto>>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(result);
        }

        if (!IsStaff && result.Value!.StudentId != GetUserId())
        {
            return Forbid();
        }

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<InvoiceDto>>> Create(
        [FromBody] CreateInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.CreateAsync(request, GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("generate-monthly")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<GenerateMonthlyResultDto>>> GenerateMonthly(
        [FromBody] GenerateMonthlyRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.GenerateMonthlyAsync(request, GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/record-meter")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<InvoiceDto>>> RecordMeter(
        int id, [FromBody] RecordMeterRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.RecordMeterAsync(id, request, GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/pay")]
    public async Task<ActionResult<Result<PaymentInitDto>>> Pay(
        int id, [FromBody] PayInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.PayAsync(id, GetUserId(), IsStaff, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return result.ErrorCode == "FORBIDDEN"
                ? Forbid()
                : BadRequest(result);
        }

        if (result.Value!.PaymentUrl.StartsWith('/'))
        {
            result.Value.PaymentUrl = $"{Request.Scheme}://{Request.Host}{result.Value.PaymentUrl}";
        }

        return Ok(result);
    }

    [HttpPost("{id:int}/confirm-payment")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<InvoiceDto>>> ConfirmPayment(
        int id, [FromBody] ConfirmPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.ConfirmPaymentAsync(id, request, GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<Result<InvoiceDto>>> Cancel(
        int id, [FromBody] CancelInvoiceRequest? request, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.CancelAsync(id, request?.Reason, GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("overdue")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<PagedResult<InvoiceDto>>> GetOverdue(
        [FromQuery] InvoiceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        filter.OverdueOnly = true;
        return Ok(await _billingService.GetPagedAsync(filter, cancellationToken));
    }

    [HttpGet("statistics")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<InvoiceStatisticsDto>> GetStatistics(
        [FromQuery] string? billingMonth, [FromQuery] int? periodId,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _billingService.GetStatisticsAsync(billingMonth, periodId, cancellationToken));
    }

    [HttpGet("{id:int}/receipt")]
    public async Task<IActionResult> GetReceipt(int id, CancellationToken cancellationToken = default)
    {
        var result = await _billingService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(result);
        }

        if (!IsStaff && result.Value!.StudentId != GetUserId())
        {
            return Forbid();
        }

        var pdf = _receiptGenerator.Generate(result.Value!);
        return File(pdf, "application/pdf", $"{result.Value!.InvoiceCode}.pdf");
    }

    [HttpGet("types")]
    [Authorize(Policy = "BQL_Or_Admin")]
    public async Task<ActionResult<IReadOnlyList<InvoiceTypeDto>>> GetTypes(CancellationToken cancellationToken = default)
    {
        return Ok(await _billingService.GetInvoiceTypesAsync(cancellationToken));
    }

    private int GetUserId()
    {
        var value = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? "0";

        return int.TryParse(value, out var id) ? id : 0;
    }

    private bool IsStaff => User.IsInRole("BQL_KTX") || User.IsInRole("Admin");
}
