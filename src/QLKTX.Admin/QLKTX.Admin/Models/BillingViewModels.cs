using QLKTX.Application.Billing.DTOs;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Models;

public class BillingListViewModel
{
    public InvoiceFilterRequest Filter { get; set; } = new();
    public PagedResult<InvoiceDto> Invoices { get; set; } = null!;
    public InvoiceStatisticsDto Statistics { get; set; } = null!;
    public IReadOnlyList<InvoiceTypeDto> Types { get; set; } = new List<InvoiceTypeDto>();
}

public class BillingCreateViewModel
{
    public CreateInvoiceRequest Form { get; set; } = new();
    public IReadOnlyList<User> Students { get; set; } = new List<User>();
    public IReadOnlyList<InvoiceTypeDto> Types { get; set; } = new List<InvoiceTypeDto>();
    public IReadOnlyList<ContractDto> Contracts { get; set; } = new List<ContractDto>();
}

public class BillingDetailsViewModel
{
    public InvoiceDto Invoice { get; set; } = null!;
    public bool CanRecordMeter { get; set; }
    public bool CanPay { get; set; }
    public bool CanCancel { get; set; }
}
