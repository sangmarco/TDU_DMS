using System.ComponentModel.DataAnnotations;
using QLKTX.Models.Entities;

namespace QLKTX.Data.DTOs;

public class RoomDto
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = null!;
    public int AreaId { get; set; }
    public string AreaName { get; set; } = null!;
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = null!;
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public int CurrentOccupancy { get; set; }
    public RoomStatus Status { get; set; }
    public decimal? PricePerMonth { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RoomCreateDto
{
    [Required]
    public int AreaId { get; set; }

    [Required]
    public int RoomTypeId { get; set; }

    [Required]
    [StringLength(20)]
    public string RoomNumber { get; set; } = null!;

    [Required]
    [Range(1, 20)]
    public int Floor { get; set; }

    [Range(1, 10)]
    public int Capacity { get; set; }

    [Range(0, 100000000)]
    public decimal? PricePerMonth { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}

public class RoomUpdateDto
{
    public int? AreaId { get; set; }
    public int? RoomTypeId { get; set; }
    public int? Floor { get; set; }
    public int? Capacity { get; set; }
    public RoomStatus? Status { get; set; }
    public decimal? PricePerMonth { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
}

public class AreaDto
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public int RoomCount { get; set; }
    public int OccupiedCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AreaCreateDto
{
    [Required]
    [StringLength(10)]
    [RegularExpression("^[A-Z0-9]+$")]
    public string Code { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(500)]
    public string? Description { get; set; }

    public int? ManagerId { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
}

public class AreaUpdateDto
{
    [StringLength(100)]
    public string? Name { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public int? ManagerId { get; set; }
    public bool? IsActive { get; set; }
    public int? SortOrder { get; set; }
}

public class UserDto
{
    public int Id { get; set; }
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public string? StudentCode { get; set; }
    public string? Department { get; set; }
    public string? ClassName { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; }
    public bool IsEmailConfirmed { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserCreateDto
{
    [Required]
    [StringLength(50)]
    public string UserName { get; set; } = null!;

    [Required]
    [EmailAddress]
    [StringLength(100)]
    public string Email { get; set; } = null!;

    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = null!;

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [Required]
    [Range(1, 3)]
    public int RoleId { get; set; }

    [StringLength(20)]
    public string? StudentCode { get; set; }

    [StringLength(100)]
    public string? Department { get; set; }

    [StringLength(50)]
    public string? ClassName { get; set; }
}

public class UserUpdateDto
{
    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(100)]
    public string? FullName { get; set; }

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    public string? StudentCode { get; set; }
    public string? Department { get; set; }
    public string? ClassName { get; set; }
    public string? AvatarUrl { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsEmailConfirmed { get; set; }
}