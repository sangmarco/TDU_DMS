using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Admin.Models;
using QLKTX.Application.Maintenance.DTOs;
using QLKTX.Application.Maintenance.Services;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Controllers;

[Authorize(Roles = "Admin,BQL_KTX")]
public class MaintenanceController : Controller
{
    private readonly IMaintenanceService _maintenanceService;
    private readonly IRepository<User> _userRepository;

    public MaintenanceController(IMaintenanceService maintenanceService, IRepository<User> userRepository)
    {
        _maintenanceService = maintenanceService;
        _userRepository = userRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] MaintenanceFilterRequest filter, CancellationToken cancellationToken)
    {
        if (filter.PageSize <= 0 || filter.PageSize == 10)
        {
            filter.PageSize = 15;
        }

        var viewModel = new MaintenanceListViewModel
        {
            Filter = filter,
            Requests = await _maintenanceService.GetPagedAsync(filter, cancellationToken)
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var result = await _maintenanceService.GetByIdAsync(id, cancellationToken);
        if (!result.IsSuccess)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(new MaintenanceDetailsViewModel
        {
            Request = result.Value!,
            Staff = await GetStaffAsync(cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, AssignMaintenanceRequest form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Dữ liệu phân công không hợp lệ";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _maintenanceService.AssignAsync(id, CurrentUserId(), form, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã phân công yêu cầu {result.Value!.RequestCode} cho {result.Value.AssigneeName}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProgress(int id, UpdateMaintenanceRequest form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Dữ liệu cập nhật không hợp lệ";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _maintenanceService.UpdateProgressAsync(id, CurrentUserId(), form, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã cập nhật yêu cầu {result.Value!.RequestCode}: {result.Value.StatusName}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CompleteMaintenanceRequest form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Dữ liệu hoàn thành không hợp lệ";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _maintenanceService.CompleteAsync(id, CurrentUserId(), form, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã hoàn thành yêu cầu {result.Value!.RequestCode}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, RejectMaintenanceRequest form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Vui lòng nhập lý do từ chối";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _maintenanceService.RejectAsync(id, CurrentUserId(), form, cancellationToken);
        if (result.IsSuccess)
        {
            TempData["Success"] = $"Đã từ chối yêu cầu {result.Value!.RequestCode}";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IReadOnlyList<User>> GetStaffAsync(CancellationToken cancellationToken)
    {
        var users = await _userRepository.GetAllAsync(
            u => (u.RoleId == 1 || u.RoleId == 2) && u.IsActive, cancellationToken);
        return users.OrderBy(u => u.FullName).ToList();
    }

    private int CurrentUserId()
    {
        var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(value, out var id) ? id : 0;
    }
}
