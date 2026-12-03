using FluentValidation;
using QLKTX.Application.Contracts.DTOs;

namespace QLKTX.Application.Contracts.Validators;

public class CreateContractRequestValidator : AbstractValidator<CreateContractRequest>
{
    public CreateContractRequestValidator()
    {
        RuleFor(x => x.RegistrationId).GreaterThan(0).WithMessage("Vui lòng chọn đăng ký đã duyệt");
        RuleFor(x => x.RoomId).GreaterThan(0).When(x => x.RoomId.HasValue).WithMessage("Phòng không hợp lệ");
        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu");
        RuleFor(x => x.MonthlyRent).GreaterThan(0).When(x => x.MonthlyRent.HasValue)
            .WithMessage("Tiền thuê phải lớn hơn 0");
        RuleFor(x => x.DepositAmount).GreaterThanOrEqualTo(0).When(x => x.DepositAmount.HasValue)
            .WithMessage("Tiền đặt cọc không được âm");
    }
}

public class TerminateContractRequestValidator : AbstractValidator<TerminateContractRequest>
{
    public TerminateContractRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Vui lòng nhập lý do chấm dứt")
            .MaximumLength(500).WithMessage("Lý do tối đa 500 ký tự");
    }
}

public class RenewContractRequestValidator : AbstractValidator<RenewContractRequest>
{
    public RenewContractRequestValidator()
    {
        RuleFor(x => x.StartDate).NotEmpty().WithMessage("Vui lòng chọn ngày bắt đầu mới");
        RuleFor(x => x.EndDate).NotEmpty().WithMessage("Vui lòng chọn ngày kết thúc mới");
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu");
        RuleFor(x => x.RoomId).GreaterThan(0).When(x => x.RoomId.HasValue).WithMessage("Phòng không hợp lệ");
        RuleFor(x => x.MonthlyRent).GreaterThan(0).When(x => x.MonthlyRent.HasValue)
            .WithMessage("Tiền thuê phải lớn hơn 0");
    }
}
