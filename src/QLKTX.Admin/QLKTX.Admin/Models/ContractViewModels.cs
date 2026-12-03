using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Application.Registrations.DTOs;

namespace QLKTX.Admin.Models;

public class ContractListViewModel
{
    public PagedResult<ContractDto> Contracts { get; set; } = new();
    public ContractFilterRequest Filter { get; set; } = new();
    public IReadOnlyList<RegistrationPeriodDto> Periods { get; set; } = new List<RegistrationPeriodDto>();
}

public class ContractCreateListViewModel
{
    public IReadOnlyList<ContractCandidateDto> Candidates { get; set; } = new List<ContractCandidateDto>();
}

public class ContractCreateFormViewModel
{
    public ContractCandidateDto Candidate { get; set; } = new();
    public CreateContractRequest Form { get; set; } = new();
}
