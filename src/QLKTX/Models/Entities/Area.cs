namespace QLKTX.Models.Entities;

public class Area : BaseEntity
{
    public string Code { get; set; } = null!;           // A, B, C
    public string Name { get; set; } = null!;           // Khu A - Nam, Khu B - Nữ
    public string? Description { get; set; }
    public int? ManagerId { get; set; }                 // Người quản lý khu (BQL)
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;

    // Navigation
    public virtual User? Manager { get; set; }
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}