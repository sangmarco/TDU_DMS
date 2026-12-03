using System.ComponentModel.DataAnnotations;
using QLKTX.Models.Entities;

namespace QLKTX.Data.DTOs;

public class RoomTypeDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int RoomCount { get; set; }
    public int OccupiedCount { get; set; }
}

public class RoomTypeCreateDto
{
    [Required(ErrorMessage = "Mã loại phòng là bắt buộc")]
    [StringLength(20, ErrorMessage = "Mã loại phòng không quá 20 ký tự")]
    [RegularExpression("^[A-Z0-9_]+$", ErrorMessage = "Mã chỉ chứa chữ hoa, số và dấu gạch dưới")]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Tên loại phòng là bắt buộc")]
    [StringLength(50, ErrorMessage = "Tên không quá 50 ký tự")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Sức chứa là bắt buộc")]
    [Range(1, 10, ErrorMessage = "Sức chứa từ 1 đến 10")]
    public int Capacity { get; set; }

    [Required(ErrorMessage = "Giá cơ bản là bắt buộc")]
    [Range(0, 100000000, ErrorMessage = "Giá không hợp lệ")]
    public decimal BasePrice { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả không quá 500 ký tự")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
}

public class RoomTypeUpdateDto
{
    [StringLength(50, ErrorMessage = "Tên không quá 50 ký tự")]
    public string? Name { get; set; }

    [Range(1, 10, ErrorMessage = "Sức chứa từ 1 đến 10")]
    public int? Capacity { get; set; }

    [Range(0, 100000000, ErrorMessage = "Giá không hợp lệ")]
    public decimal? BasePrice { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả không quá 500 ký tự")]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }
    public int? SortOrder { get; set; }
}

public class RoomTypeSelectDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
}