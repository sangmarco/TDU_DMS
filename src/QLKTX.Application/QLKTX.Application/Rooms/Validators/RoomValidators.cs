using FluentValidation;
using QLKTX.Application.Rooms.DTOs;

namespace QLKTX.Application.Rooms.Validators;

public class AreaRequestValidator : AbstractValidator<AreaRequest>
{
    public AreaRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20).WithMessage("Mã khu nhà không hợp lệ");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage("Tên khu nhà không hợp lệ");
        RuleFor(x => x.Description).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự");
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 999).WithMessage("Thứ tự hiển thị phải từ 0 đến 999");
    }
}

public class RoomTypeRequestValidator : AbstractValidator<RoomTypeRequest>
{
    public RoomTypeRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20).WithMessage("Mã loại phòng không hợp lệ");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100).WithMessage("Tên loại phòng không hợp lệ");
        RuleFor(x => x.Capacity).InclusiveBetween(1, 50).WithMessage("Sức chứa phải từ 1 đến 50");
        RuleFor(x => x.BasePrice).GreaterThanOrEqualTo(0).WithMessage("Giá cơ bản không được âm");
    }
}

public class RoomRequestValidator : AbstractValidator<RoomRequest>
{
    public RoomRequestValidator()
    {
        RuleFor(x => x.AreaId).GreaterThan(0).WithMessage("Vui lòng chọn khu nhà");
        RuleFor(x => x.RoomTypeId).GreaterThan(0).WithMessage("Vui lòng chọn loại phòng");
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(20).WithMessage("Số phòng không hợp lệ");
        RuleFor(x => x.Floor).InclusiveBetween(1, 50).WithMessage("Tầng phải từ 1 đến 50");
        RuleFor(x => x.Capacity).InclusiveBetween(1, 50).When(x => x.Capacity.HasValue)
            .WithMessage("Sức chứa phải từ 1 đến 50");
        RuleFor(x => x.PricePerMonth).GreaterThanOrEqualTo(0).When(x => x.PricePerMonth.HasValue)
            .WithMessage("Giá thuê không được âm");
    }
}
