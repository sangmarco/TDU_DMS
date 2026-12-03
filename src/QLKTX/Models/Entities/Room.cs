namespace QLKTX.Models.Entities;

public class Room : BaseEntity
{
    public int AreaId { get; set; }
    public int RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = null!;      // A-101, B-201
    public int Floor { get; set; }                       // Tầng
    public int Capacity { get; set; }                    // Sức chứa thực tế (có thể khác RoomType)
    public int CurrentOccupancy { get; set; } = 0;       // Số SV hiện tại
    public RoomStatus Status { get; set; } = RoomStatus.Available; // Available, Occupied, Maintenance, Locked
    public decimal? PricePerMonth { get; set; }          // Giá override (null = dùng RoomType.BasePrice)
    public string? Description { get; set; }             // Ghi chú

    // Navigation
    public virtual Area Area { get; set; } = null!;
    public virtual RoomType RoomType { get; set; } = null!;
    public virtual ICollection<RoomDevice> Devices { get; set; } = new List<RoomDevice>();
    public virtual ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}

public enum RoomStatus
{
    Available = 1,      // Trống
    Occupied = 2,       // Đang ở
    Maintenance = 3,    // Bảo trì
    Locked = 4          // Khóa (không cho ở)
}