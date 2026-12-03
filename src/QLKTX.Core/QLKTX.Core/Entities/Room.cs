using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class Area : BaseEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int? ManagerId { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;

    public virtual User? Manager { get; set; }
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class RoomType : BaseEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Capacity { get; set; }
    public decimal BasePrice { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class Room : BaseEntity
{
    public int AreaId { get; set; }
    public int RoomTypeId { get; set; }
    public string RoomNumber { get; set; } = null!;
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public int CurrentOccupancy { get; set; } = 0;
    public RoomStatus Status { get; set; } = RoomStatus.Available;
    public decimal? PricePerMonth { get; set; }
    public string? Description { get; set; }
    public byte[]? Version { get; set; }

    public virtual Area Area { get; set; } = null!;
    public virtual RoomType RoomType { get; set; } = null!;
    public virtual ICollection<RoomDevice> Devices { get; set; } = new List<RoomDevice>();
    public virtual ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}

public class RoomDevice : BaseEntity
{
    public int RoomId { get; set; }
    public string Name { get; set; } = null!;
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public decimal? PurchasePrice { get; set; }
    public DeviceStatus Status { get; set; } = DeviceStatus.Working;

    public virtual Room Room { get; set; } = null!;
}

public enum RoomStatus
{
    Available = 1,
    Occupied = 2,
    Maintenance = 3,
    Locked = 4
}

public enum DeviceStatus
{
    Working = 1,
    Damaged = 2,
    UnderRepair = 3,
    Replaced = 4
}