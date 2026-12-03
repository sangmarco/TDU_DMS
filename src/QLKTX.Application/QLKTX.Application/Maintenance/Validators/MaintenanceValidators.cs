using FluentValidation;
using QLKTX.Application.Maintenance.DTOs;

namespace QLKTX.Application.Maintenance.Validators;

public class CreateMaintenanceRequestValidator : AbstractValidator<CreateMaintenanceRequest>
{
    public CreateMaintenanceRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Priority).InclusiveBetween(1, 4);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ImageUrls).MaximumLength(1000);
        RuleFor(x => x.RoomId).GreaterThan(0).When(x => x.RoomId.HasValue);
    }
}

public class AssignMaintenanceRequestValidator : AbstractValidator<AssignMaintenanceRequest>
{
    public AssignMaintenanceRequestValidator()
    {
        RuleFor(x => x.AssignedTo).GreaterThan(0);
        RuleFor(x => x.EstimatedCost).GreaterThanOrEqualTo(0).When(x => x.EstimatedCost.HasValue);
    }
}

public class UpdateMaintenanceRequestValidator : AbstractValidator<UpdateMaintenanceRequest>
{
    public UpdateMaintenanceRequestValidator()
    {
        RuleFor(x => x.Status).InclusiveBetween(3, 4);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.EstimatedCost).GreaterThanOrEqualTo(0).When(x => x.EstimatedCost.HasValue);
        RuleFor(x => x.ActualCost).GreaterThanOrEqualTo(0).When(x => x.ActualCost.HasValue);
        RuleFor(x => x.ImageUrls).MaximumLength(1000);
    }
}

public class CompleteMaintenanceRequestValidator : AbstractValidator<CompleteMaintenanceRequest>
{
    public CompleteMaintenanceRequestValidator()
    {
        RuleFor(x => x.ActualCost).GreaterThanOrEqualTo(0).When(x => x.ActualCost.HasValue);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ImageUrls).MaximumLength(1000);
    }
}

public class RejectMaintenanceRequestValidator : AbstractValidator<RejectMaintenanceRequest>
{
    public RejectMaintenanceRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public class RateMaintenanceRequestValidator : AbstractValidator<RateMaintenanceRequest>
{
    public RateMaintenanceRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween((byte)1, (byte)5);
        RuleFor(x => x.Feedback).MaximumLength(500);
    }
}
