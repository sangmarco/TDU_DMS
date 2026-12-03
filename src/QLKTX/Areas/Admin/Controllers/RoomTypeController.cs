using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLKTX.Data.DTOs;
using QLKTX.Data.Services;

namespace QLKTX.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,BQL_KTX")]
[Route("Admin/[controller]")]
public class RoomTypeController : Controller
{
    private readonly IRoomTypeService _roomTypeService;
    private readonly ILogger<RoomTypeController> _logger;

    public RoomTypeController(IRoomTypeService roomTypeService, ILogger<RoomTypeController> logger)
    {
        _roomTypeService = roomTypeService;
        _logger = logger;
    }

    // GET: Admin/RoomType
    public async Task<IActionResult> Index(
        int page = 1, int pageSize = 20,
        string? search = null, bool? isActive = null,
        string? sortBy = "sortorder", bool sortDesc = false)
    {
        var filters = new Dictionary<string, object?>();
        if (isActive.HasValue) filters["isActive"] = isActive.Value;

        var result = await _roomTypeService.GetPagedAsync(page, pageSize, search, filters, sortBy, sortDesc);

        if (result.IsFailure)
        {
            TempData["Error"] = result.Error.Message;
            return View(new PagedResult<RoomTypeDto>());
        }

        ViewBag.Search = search;
        ViewBag.IsActive = isActive;
        ViewBag.SortBy = sortBy;
        ViewBag.SortDesc = sortDesc;

        return View(result.Value);
    }

    // GET: Admin/RoomType/Create
    public IActionResult Create()
    {
        return View(new RoomTypeCreateDto());
    }

    // POST: Admin/RoomType/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomTypeCreateDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        var userId = int.Parse(User.FindFirst("sub")?.Value ?? "0");
        var result = await _roomTypeService.CreateAsync(dto, userId);

        if (result.IsFailure)
        {
            ModelState.AddModelError("", result.Error.Message);
            return View(dto);
        }

        TempData["Success"] = "Tạo loại phòng thành công";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/RoomType/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _roomTypeService.GetByIdAsync(id);
        if (result.IsFailure)
        {
            TempData["Error"] = result.Error.Message;
            return RedirectToAction(nameof(Index));
        }

        var updateDto = new RoomTypeUpdateDto
        {
            Name = result.Value.Name,
            Capacity = result.Value.Capacity,
            BasePrice = result.Value.BasePrice,
            Description = result.Value.Description,
            IsActive = result.Value.IsActive,
            SortOrder = 0 // Will be loaded from entity if needed
        };

        ViewBag.RoomType = result.Value;
        return View(updateDto);
    }

    // POST: Admin/RoomType/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoomTypeUpdateDto dto)
    {
        if (!ModelState.IsValid)
        {
            var entityResult = await _roomTypeService.GetByIdAsync(id);
            ViewBag.RoomType = entityResult.Value;
            return View(dto);
        }

        var userId = int.Parse(User.FindFirst("sub")?.Value ?? "0");
        var result = await _roomTypeService.UpdateAsync(id, dto, userId);

        if (result.IsFailure)
        {
            ModelState.AddModelError("", result.Error.Message);
            var entityResult = await _roomTypeService.GetByIdAsync(id);
            ViewBag.RoomType = entityResult.Value;
            return View(dto);
        }

        TempData["Success"] = "Cập nhật loại phòng thành công";
        return RedirectToAction(nameof(Index));
    }

    // GET: Admin/RoomType/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var result = await _roomTypeService.GetByIdAsync(id);
        if (result.IsFailure)
        {
            TempData["Error"] = result.Error.Message;
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    // POST: Admin/RoomType/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = int.Parse(User.FindFirst("sub")?.Value ?? "0");
        var result = await _roomTypeService.DeleteAsync(id, userId);

        if (result.IsFailure)
        {
            TempData["Error"] = result.Error.Message;
        }
        else
        {
            TempData["Success"] = "Xóa loại phòng thành công";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Admin/RoomType/Activate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id, bool activate)
    {
        var userId = int.Parse(User.FindFirst("sub")?.Value ?? "0");
        var result = await _roomTypeService.ActivateAsync(id, activate, userId);

        if (result.IsFailure)
            TempData["Error"] = result.Error.Message;
        else
            TempData["Success"] = activate ? "Kích hoạt thành công" : "Vô hiệu hóa thành công";

        return RedirectToAction(nameof(Index));
    }

    // API: Admin/RoomType/CheckCode
    [HttpGet]
    [Route("CheckCode")]
    public async Task<JsonResult> CheckCode(string code, int? excludeId = null)
    {
        var result = await _roomTypeService.CheckCodeUniqueAsync(code, excludeId);
        return Json(new { valid = result.IsSuccess });
    }

    // API: Admin/RoomType/SelectList
    [HttpGet]
    [Route("SelectList")]
    public async Task<JsonResult> SelectList()
    {
        var result = await _roomTypeService.GetActiveForSelectAsync();
        return Json(result.IsSuccess ? result.Value : Array.Empty<RoomTypeSelectDto>());
    }
}