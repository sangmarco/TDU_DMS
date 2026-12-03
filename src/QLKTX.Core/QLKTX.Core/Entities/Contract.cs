using QLKTX.Core.Common.Entities;

namespace QLKTX.Core.Entities;

public class Contract : BaseEntity
{
    public string ContractCode { get; set; } = null!;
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

    public virtual Registration Registration { get; set; } = null!;
    public virtual User Student { get; set; } = null!;
    public virtual Room Room { get; set; } = null!;
    public virtual RegistrationPeriod RegistrationPeriod { get; set; } = null!;
    public virtual User? Approver { get; set; }
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public enum ContractStatus
{
    Draft = 1,
    Active = 2,
    Expired = 3,
    Terminated = 4,
    Renewed = 5
}

public static class ContractStatusExtensions
{
    public static string ToDisplayName(this ContractStatus status) => status switch
    {
        ContractStatus.Draft => "Chờ ký",
        ContractStatus.Active => "Hiệu lực",
        ContractStatus.Expired => "Hết hạn",
        ContractStatus.Terminated => "Đã chấm dứt",
        ContractStatus.Renewed => "Đã gia hạn",
        _ => status.ToString()
    };

    public static bool IsOpen(this ContractStatus status)
        => status is ContractStatus.Draft or ContractStatus.Active;
}