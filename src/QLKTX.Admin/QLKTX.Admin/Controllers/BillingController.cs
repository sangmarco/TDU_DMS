using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Admin.Models;
using QLKTX.Application.Billing.DTOs;
using QLKTX.Application.Billing.Services;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Application.Contracts.Services;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Controllers;

[Authorize(Roles = "Admin,BQL_KTX")]
public class BillingController : Controller
{
    private static readonly HashSet<string> MeterTypeCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ELECTRICITY", "WATER"
    };

    private readonly IBillingService _billingService;
    private readonly IContractService _contractService;
    private readonly IRepository<User> _userRepository;
    private readonly IRepository<Role> _roleRepository;
    private readonly InvoiceReceiptPdfGenerator _receiptGenerator;

    public BillingController(
        IBillingService billingService,
        IContractService contractService,
        IRepository<User> userRepository,
        IRepository<Role> roleRepository,
        InvoiceReceiptPdfGenerator receiptGenerator)
    {
        _billingService = billingService;
        _contractService = contractService;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _receiptGenerator = receiptGenerator;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] InvoiceFilterRequest filter, CancellationToken cancellationToken)
    {
        if (filter.PageSize <= 0 || filter.PageSize == 10)
        {
            filter.PageSize = 15;
        }

        var viewModel = new BillingListViewModel
        {
            Filter = filter,
            Invoices = await _billingService.GetPagedAsync(filter, cancellationToken),
            Statistics = await _billingService.GetStatisticsAsync(filter.BillingMonth, filter.PeriodId, cancellationToken),
            Types = await _billingService.GetInvoiceTypesAsync(cancellationToken)
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _billingService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var invoice = result.Value!;
        var remaining = invoice.Amount - invoice.PaidAmount;
        var isMeterType = MeterTypeCodes.Contains(invoice.InvoiceTypeCode);

        return View(new BillingDetailsViewModel
        {
            Invoice = invoice,
            CanRecordMeter = isMeterType &&
                             invoice.Status is InvoiceStatus.Unpaid or InvoiceStatus.Partial or InvoiceStatus.Overdue &&
                             invoice.PaidAmount == 0,
            CanPay = invoice.Status.IsPayable() && invoice.Amount > 0 && remaining > 0,
            CanCancel = invoice.Status is not (InvoiceStatus.Paid or InvoiceStatus.Cancelled) &&
                        invoice.PaidAmount == 0
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var viewModel = await BuildCreateViewModelAsync(new CreateInvoiceRequest
        {
            BillingMonth = DateTime.Today.ToString("yyyy-MM"),
            DueDate = DateTime.Today.AddDays(10)
        }, cancellationToken);

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateInvoiceRequest form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildCreateViewModelAsync(form, cancellationToken));
        }

        form.DueDate = ToUtc(form.DueDate);
        var result = await _billingService.CreateAsync(form, CurrentUserId(), cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(await BuildCreateViewModelAsync(form, cancellationToken));
        }

        TempData["Success"] = $"Đã tạo hóa đơn {result.Value!.InvoiceCode} cho {result.Value.StudentName}";
        return RedirectToAction(nameof(Details), new { id = result.Value.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordMeter(int id, RecordMeterRequest form, CancellationToken cancellationToken)
    {
        var result = await _billingService.RecordMeterAsync(id, form, CurrentUserId(), cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã ghi chỉ số, số tiền hóa đơn {result.Value!.InvoiceCode}: " +
                                  $"{result.Value.Amount.ToString("N0")} đ";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(int id, ConfirmPaymentRequest form, CancellationToken cancellationToken)
    {
        var result = await _billingService.ConfirmPaymentAsync(id, form, CurrentUserId(), cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã ghi nhận thanh toán {form.Amount.ToString("N0")} đ cho {result.Value!.InvoiceCode} " +
                                  $"(trạng thái: {result.Value.Status.ToDisplayName()})";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken cancellationToken)
    {
        var result = await _billingService.CancelAsync(id, reason, CurrentUserId(), cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã hủy hóa đơn {result.Value!.InvoiceCode}";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateMonthly(string? billingMonth, CancellationToken cancellationToken)
    {
        var result = await _billingService.GenerateMonthlyAsync(
            new GenerateMonthlyRequest { BillingMonth = billingMonth }, CurrentUserId(), cancellationToken);

        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var value = result.Value!;
        TempData["Success"] = $"Đã phát hành {value.InvoicesCreated} hóa đơn tháng {value.BillingMonth} " +
                              $"(tổng {value.TotalAmount.ToString("N0")} đ, " +
                              $"{value.StudentsNotified} sinh viên được thông báo, " +
                              $"{value.OverdueMarked} hóa đơn chuyển quá hạn)";

        return RedirectToAction(nameof(Index), new { billingMonth });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkOverdue(CancellationToken cancellationToken)
    {
        var count = await _billingService.MarkOverdueAsync(cancellationToken);
        TempData["Success"] = count == 0
            ? "Không có hóa đơn nào cần chuyển sang quá hạn"
            : $"Đã chuyển {count} hóa đơn sang trạng thái quá hạn";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> DownloadReceipt(int id, CancellationToken cancellationToken)
    {
        var result = await _billingService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var pdf = _receiptGenerator.Generate(result.Value!);
        return File(pdf, "application/pdf", $"{result.Value!.InvoiceCode}.pdf");
    }

    private async Task<BillingCreateViewModel> BuildCreateViewModelAsync(
        CreateInvoiceRequest form, CancellationToken cancellationToken)
    {
        var studentRole = await _roleRepository.FirstOrDefaultAsync(r => r.Name == "SinhVien", cancellationToken);
        var students = studentRole == null
            ? Array.Empty<User>()
            : (await _userRepository.GetAllAsync(
                u => u.RoleId == studentRole.Id && u.IsActive, cancellationToken))
                .OrderBy(u => u.FullName)
                .ToArray();

        var contracts = await _contractService.GetPagedAsync(new ContractFilterRequest
        {
            Page = 1,
            PageSize = 100,
            Status = ContractStatus.Active
        }, cancellationToken);

        return new BillingCreateViewModel
        {
            Form = form,
            Students = students,
            Types = await _billingService.GetInvoiceTypesAsync(cancellationToken),
            Contracts = contracts.Items
        };
    }

    private int CurrentUserId()
    {
        var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : 0;
    }

    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();
}
