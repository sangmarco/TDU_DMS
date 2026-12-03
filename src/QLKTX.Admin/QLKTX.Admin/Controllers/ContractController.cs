using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Admin.Models;
using QLKTX.Admin.Services;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Application.Contracts.Services;
using QLKTX.Application.Registrations.Services;

namespace QLKTX.Admin.Controllers;

[Authorize(Roles = "Admin,BQL_KTX")]
public class ContractController : Controller
{
    private readonly IContractService _contractService;
    private readonly IRegistrationPeriodService _periodService;
    private readonly ContractPdfGenerator _pdfGenerator;

    public ContractController(
        IContractService contractService,
        IRegistrationPeriodService periodService,
        ContractPdfGenerator pdfGenerator)
    {
        _contractService = contractService;
        _periodService = periodService;
        _pdfGenerator = pdfGenerator;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ContractFilterRequest filter, CancellationToken cancellationToken)
    {
        var viewModel = new ContractListViewModel
        {
            Filter = filter,
            Contracts = await _contractService.GetPagedAsync(filter, cancellationToken),
            Periods = await _periodService.GetAllAsync(cancellationToken: cancellationToken)
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _contractService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? registrationId, CancellationToken cancellationToken)
    {
        if (registrationId == null)
        {
            return View(new ContractCreateListViewModel
            {
                Candidates = await _contractService.GetCandidatesAsync(cancellationToken)
            });
        }

        var candidate = await _contractService.GetCandidateAsync(registrationId.Value, cancellationToken);
        if (!candidate.IsSuccess)
        {
            TempData["Error"] = candidate.Error;
            return RedirectToAction(nameof(Create));
        }

        var value = candidate.Value!;
        var start = ToLocal(value.PeriodStartDate).Date;
        var end = ToLocal(value.PeriodEndDate).Date;

        return View("CreateForm", new ContractCreateFormViewModel
        {
            Candidate = value,
            Form = new CreateContractRequest
            {
                RegistrationId = value.RegistrationId,
                RoomId = value.AssignedRoomId,
                StartDate = start,
                EndDate = end,
                MonthlyRent = value.RoomPrice,
                DepositAmount = value.RoomPrice
            }
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateContractRequest request, CancellationToken cancellationToken)
    {
        var result = await _contractService.CreateAsync(ToUtc(request), CurrentUserId(), cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);

            var candidate = await _contractService.GetCandidateAsync(request.RegistrationId, cancellationToken);
            return View("CreateForm", new ContractCreateFormViewModel
            {
                Candidate = candidate.Value ?? new ContractCandidateDto(),
                Form = request
            });
        }

        TempData["Success"] = $"Đã lập hợp đồng {result.Value!.ContractCode} cho {result.Value.StudentName}";
        return RedirectToAction(nameof(Details), new { id = result.Value.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sign(int id, CancellationToken cancellationToken)
    {
        var result = await _contractService.SignAsync(id, CurrentUserId(), true, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã ký hợp đồng {result.Value!.ContractCode}, phòng {result.Value.RoomNumber} chuyển sang Đang ở";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Terminate(int id, string reason, CancellationToken cancellationToken)
    {
        var result = await _contractService.TerminateAsync(
            id, CurrentUserId(), new TerminateContractRequest { Reason = reason }, cancellationToken);

        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã chấm dứt hợp đồng {result.Value!.ContractCode}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Renew(int id, DateTime startDate, DateTime endDate, decimal? monthlyRent, CancellationToken cancellationToken)
    {
        var request = new RenewContractRequest
        {
            StartDate = ToUtc(startDate),
            EndDate = ToUtc(endDate),
            MonthlyRent = monthlyRent
        };

        var result = await _contractService.RenewAsync(id, CurrentUserId(), request, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã gia hạn, hợp đồng mới {result.Value!.ContractCode} đang chờ ký";
            return RedirectToAction(nameof(Details), new { id = result.Value.Id });
        }

        TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadPdf(int id, CancellationToken cancellationToken)
    {
        var result = await _contractService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        var contract = result.Value!;
        var bytes = _pdfGenerator.Generate(contract);
        return File(bytes, "application/pdf", $"{contract.ContractCode}.pdf");
    }

    private int CurrentUserId()
        => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

    private static CreateContractRequest ToUtc(CreateContractRequest request) => new()
    {
        RegistrationId = request.RegistrationId,
        RoomId = request.RoomId,
        StartDate = request.StartDate.HasValue ? ToUtc(request.StartDate.Value) : null,
        EndDate = request.EndDate.HasValue ? ToUtc(request.EndDate.Value) : null,
        MonthlyRent = request.MonthlyRent,
        DepositAmount = request.DepositAmount
    };

    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(value, DateTimeKind.Unspecified), TimeZoneInfo.Local);

    private static DateTime ToLocal(DateTime value)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value, DateTimeKind.Utc), TimeZoneInfo.Local);
}
