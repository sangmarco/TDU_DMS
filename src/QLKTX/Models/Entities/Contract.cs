namespace QLKTX.Models.Entities;

public class Contract : BaseEntity
{
    public string ContractCode { get; set; } = null!;   // HD-2024-0001
    public int RegistrationId { get; set; }
    public int StudentId { get; set; }
    public int RoomId { get; set; }
    public int RegistrationPeriodId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal DepositAmount { get; set; } = 0;
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public DateTime? SignedAt { get; set; }
    public int? ApprovedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? TerminatedAt { get; set; }
    public string? TerminationReason { get; set; }
    public string? ContractFileUrl { get; set; }

    // Navigation
    public virtual Registration Registration { get; set; } = null!;
    public virtual User Student { get; set; } = null!;
    public virtual Room Room { get; set; } = null!;
    public virtual RegistrationPeriod RegistrationPeriod { get; set; } = null!;
    public virtual User? Approver { get; set; }
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public enum ContractStatus
{
    Draft = 1,        // Bản nháp
    Active = 2,       // Hiệu lực
    Expired = 3,      // Hết hạn
    Terminated = 4,   // Chấm dứt sớm
    Renewed = 5       // Đã gia hạn (tạo mới)
}