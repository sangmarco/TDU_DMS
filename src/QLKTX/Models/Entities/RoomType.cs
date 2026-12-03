namespace QLKTX.Models.Entities;

public class RoomType : BaseEntity
{
    public string Code { get; set; } = null!;           // SINGLE, DOUBLE, QUAD, VIP
    public string Name { get; set; } = null!;           // Phòng đơn, Phòng đôi, Phòng 4 người, VIP
    public int Capacity { get; set; }                   // Sức chứa: 1, 2, 4, 2
    public decimal BasePrice { get; set; }              // Giá cơ bản/tháng
    public string? Description { get; set; }            // Mô tả tiện nghi
    public bool IsActive { get; set; } = true;          // Trạng thái hoạt động

    // Navigation
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}