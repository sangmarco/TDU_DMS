using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Admin.Models;
using QLKTX.Application.Registrations.DTOs;
using QLKTX.Application.Registrations.Services;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Application.Rooms.Services;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Controllers;

[Authorize(Roles = "Admin,BQL_KTX")]
public class RegistrationController : Controller
{
    private readonly IRegistrationService _registrationService;
    private readonly IRegistrationPeriodService _periodService;
    private readonly IRoomService _roomService;

    public RegistrationController(
        IRegistrationService registrationService,
        IRegistrationPeriodService periodService,
        IRoomService roomService)
    {
        _registrationService = registrationService;
        _periodService = periodService;
        _roomService = roomService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] RegistrationFilterRequest filter, CancellationToken cancellationToken)
    {
        var availableRooms = await _roomService.GetPagedAsync(
            new RoomFilterRequest { Status = RoomStatus.Available, Page = 1, PageSize = 100 },
            cancellationToken);

        var viewModel = new RegistrationListViewModel
        {
            Filter = filter,
            Registrations = await _registrationService.GetPagedAsync(filter, cancellationToken),
            Periods = await _periodService.GetAllAsync(cancellationToken: cancellationToken),
            AvailableRooms = availableRooms.Items
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool approve, string? rejectionReason, CancellationToken cancellationToken)
    {
        var reviewerId = CurrentUserId();
        var result = await _registrationService.ReviewAsync(
            id,
            reviewerId,
            new ReviewRegistrationRequest { Approve = approve, RejectionReason = rejectionReason },
            cancellationToken);

        if (result.IsSuccess)
        {
            TempData["Success"] = approve
                ? $"Đã duyệt đăng ký của {result.Value!.StudentName}"
                : $"Đã từ chối đăng ký của {result.Value!.StudentName}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index), FilterRouteValues());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, int roomId, CancellationToken cancellationToken)
    {
        var result = await _registrationService.AssignRoomAsync(id, CurrentUserId(), roomId, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] =
                $"Đã phân phòng {result.Value!.AssignedRoomNumber} cho {result.Value.StudentName}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index), FilterRouteValues());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AutoAssign(int id, CancellationToken cancellationToken)
    {
        var result = await _registrationService.AutoAssignRoomAsync(id, CurrentUserId(), cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] =
                $"Đã tự động phân phòng {result.Value!.AssignedRoomNumber} cho {result.Value.StudentName}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index), FilterRouteValues());
    }

    [HttpGet]
    public async Task<IActionResult> PeriodIndex(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var viewModel = new RegistrationPeriodListViewModel
        {
            Search = search,
            Periods = await _periodService.GetPagedAsync(search, page, 10, cancellationToken)
        };

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult PeriodCreate()
    {
        var now = DateTime.Now;
        return View(new RegistrationPeriodRequest
        {
            StartDate = now.Date,
            EndDate = now.Date.AddMonths(6),
            RegistrationOpen = now,
            RegistrationClose = now.AddDays(14)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PeriodCreate(RegistrationPeriodRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var result = await _periodService.CreateAsync(ToUtc(request), cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(request);
        }

        TempData["Success"] = $"Đã tạo kỳ đăng ký {result.Value!.Name}";
        return RedirectToAction(nameof(PeriodIndex));
    }

    [HttpGet]
    public async Task<IActionResult> PeriodEdit(int id, CancellationToken cancellationToken)
    {
        var result = await _periodService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(PeriodIndex));
        }

        var period = result.Value!;
        ViewData["PeriodId"] = period.Id;
        return View(ToLocal(new RegistrationPeriodRequest
        {
            Code = period.Code,
            Name = period.Name,
            StartDate = period.StartDate,
            EndDate = period.EndDate,
            RegistrationOpen = period.RegistrationOpen,
            RegistrationClose = period.RegistrationClose,
            IsActive = period.IsActive
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PeriodEdit(int id, RegistrationPeriodRequest request, CancellationToken cancellationToken)
    {
        ViewData["PeriodId"] = id;

        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var result = await _periodService.UpdateAsync(id, ToUtc(request), cancellationToken);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(request);
        }

        TempData["Success"] = $"Đã cập nhật kỳ đăng ký {result.Value!.Name}";
        return RedirectToAction(nameof(PeriodIndex));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PeriodDelete(int id, CancellationToken cancellationToken)
    {
        var result = await _periodService.DeleteAsync(id, cancellationToken);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? "Đã xóa kỳ đăng ký" : result.Error;
        return RedirectToAction(nameof(PeriodIndex));
    }

    private int CurrentUserId()
        => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

    private object FilterRouteValues() => new
    {
        periodId = Request.Query["periodId"].ToString(),
        status = Request.Query["status"].ToString(),
        search = Request.Query["search"].ToString(),
        page = Request.Query["page"].ToString()
    };

    // Form datetime-local là giờ máy chủ, DB lưu UTC
    private static RegistrationPeriodRequest ToUtc(RegistrationPeriodRequest request) => new()
    {
        Code = request.Code,
        Name = request.Name,
        StartDate = ToUtc(request.StartDate),
        EndDate = ToUtc(request.EndDate),
        RegistrationOpen = ToUtc(request.RegistrationOpen),
        RegistrationClose = ToUtc(request.RegistrationClose),
        IsActive = request.IsActive
    };

    private static RegistrationPeriodRequest ToLocal(RegistrationPeriodRequest request) => new()
    {
        Code = request.Code,
        Name = request.Name,
        StartDate = ToLocal(request.StartDate),
        EndDate = ToLocal(request.EndDate),
        RegistrationOpen = ToLocal(request.RegistrationOpen),
        RegistrationClose = ToLocal(request.RegistrationClose),
        IsActive = request.IsActive
    };

    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(value, DateTimeKind.Unspecified), TimeZoneInfo.Local);

    private static DateTime ToLocal(DateTime value)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(value, DateTimeKind.Utc), TimeZoneInfo.Local);
}
