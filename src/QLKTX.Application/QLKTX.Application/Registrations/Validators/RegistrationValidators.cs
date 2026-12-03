using FluentValidation;
using QLKTX.Application.Registrations.DTOs;

namespace QLKTX.Application.Registrations.Validators;

public class RegistrationPeriodRequestValidator : AbstractValidator<RegistrationPeriodRequest>
{
    public RegistrationPeriodRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20).WithMessage("Mã kỳ đăng ký không hợp lệ");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage("Tên kỳ đăng ký không hợp lệ");
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu");
        RuleFor(x => x.RegistrationClose).GreaterThan(x => x.RegistrationOpen)
            .WithMessage("Thời điểm đóng đăng ký phải sau thời điểm mở");
    }
}

public class RegisterForRoomRequestValidator : AbstractValidator<RegisterForRoomRequest>
{
    public RegisterForRoomRequestValidator()
    {
        RuleFor(x => x.PreferredAreaId).GreaterThan(0).WithMessage("Vui lòng chọn khu nhà mong muốn");
        RuleFor(x => x.PreferredAreaId2)
            .NotEqual(x => x.PreferredAreaId)
            .When(x => x.PreferredAreaId2.HasValue)
            .WithMessage("Khu nhà nguyện vọng 2 phải khác nguyện vọng 1");
        RuleFor(x => x.PreferredFloor).InclusiveBetween(1, 50).When(x => x.PreferredFloor.HasValue)
            .WithMessage("Tầng mong muốn phải từ 1 đến 50");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự");
    }
}

public class ReviewRegistrationRequestValidator : AbstractValidator<ReviewRegistrationRequest>
{
    public ReviewRegistrationRequestValidator()
    {
        RuleFor(x => x.RejectionReason)
            .NotEmpty()
            .When(x => !x.Approve)
            .WithMessage("Vui lòng nhập lý do từ chối")
            .MaximumLength(500).WithMessage("Lý do từ chối tối đa 500 ký tự");
    }
}
