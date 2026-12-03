using System.ComponentModel.DataAnnotations;
using QLKTX.Application.Common.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Contracts.DTOs;

public class ContractDto
{
    public int Id { get; set; }
    public string ContractCode { get; set; } = null!;
    public int RegistrationId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public string? StudentCode { get; set; }
    public string StudentEmail { get; set; } = null!;
    public string? StudentClassName { get; set; }
    public string? StudentPhone { get; set; }
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = null!;
    public int RoomFloor { get; set; }
    public string AreaName { get; set; } = null!;
    public string? RoomTypeName { get; set; }
    public int RegistrationPeriodId { get; set; }
    public string PeriodName { get; set; } = null!;
    public DateTime PeriodStartDate { get; set; }
    public DateTime PeriodEndDate { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal DepositAmount { get; set; }
    public ContractStatus Status { get; set; }
    public DateTime? SignedAt { get; set; }
    public int? ApprovedById { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? TerminatedAt { get; set; }
    public string? TerminationReason { get; set; }
    public string? ContractFileUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<ContractInvoiceDto> Invoices { get; set; } = new List<ContractInvoiceDto>();
}

public class ContractInvoiceDto
{
    public int Id { get; set; }
    public string InvoiceCode { get; set; } = null!;
    public string InvoiceTypeName { get; set; } = null!;
    public string BillingMonth { get; set; } = null!;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTime DueDate { get; set; }
}

public class ContractFilterRequest : PagedRequest
{
    public int? StudentId { get; set; }
    public int? RoomId { get; set; }
    public ContractStatus? Status { get; set; }
    public int? PeriodId { get; set; }
}

public class CreateContractRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn đăng ký đã duyệt")]
    public int RegistrationId { get; set; }

    public int? RoomId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal? MonthlyRent { get; set; }
    public decimal? DepositAmount { get; set; }
}

public class TerminateContractRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do chấm dứt")]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string Reason { get; set; } = null!;
}

public class RenewContractRequest
{
    [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu mới")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc mới")]
    public DateTime EndDate { get; set; }

    public int? RoomId { get; set; }
    public decimal? MonthlyRent { get; set; }
}

public class ContractCandidateDto
{
    public int RegistrationId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public string? StudentCode { get; set; }
    public string? StudentClassName { get; set; }
    public int PeriodId { get; set; }
    public string PeriodName { get; set; } = null!;
    public DateTime PeriodStartDate { get; set; }
    public DateTime PeriodEndDate { get; set; }
    public int? AssignedRoomId { get; set; }
    public string? AssignedRoomNumber { get; set; }
    public string? AreaName { get; set; }
    public int? RoomCapacity { get; set; }
    public decimal? RoomPrice { get; set; }
}
