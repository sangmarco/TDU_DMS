using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Maintenance.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.Admin.Models;

public class MaintenanceListViewModel
{
    public MaintenanceFilterRequest Filter { get; set; } = new();
    public PagedResult<MaintenanceRequestDto> Requests { get; set; } = new();
}

public class MaintenanceDetailsViewModel
{
    public MaintenanceRequestDto Request { get; set; } = null!;
    public IReadOnlyList<User> Staff { get; set; } = Array.Empty<User>();
    public bool CanAssign => Request.Status is MaintenanceStatus.Submitted or MaintenanceStatus.Assigned;
    public bool CanProgress => Request.Status is MaintenanceStatus.Assigned or MaintenanceStatus.InProgress or MaintenanceStatus.WaitingParts;
    public bool CanComplete => Request.Status is MaintenanceStatus.InProgress or MaintenanceStatus.WaitingParts;
    public bool CanReject => Request.Status is MaintenanceStatus.Submitted or MaintenanceStatus.Assigned;
}
