using FluentValidation;
using QLKTX.Application.Billing.DTOs;

namespace QLKTX.Application.Billing.Validators;

public class CreateInvoiceValidator : AbstractValidator<CreateInvoiceRequest>
{
    public CreateInvoiceValidator()
    {
        RuleFor(x => x.StudentId).GreaterThan(0).WithMessage("Vui lòng chọn sinh viên");
        RuleFor(x => x.InvoiceTypeId).GreaterThan(0).WithMessage("Vui lòng chọn loại hóa đơn");
        RuleFor(x => x.BillingMonth)
            .NotEmpty().WithMessage("Vui lòng nhập tháng hóa đơn")
            .Matches(@"^\d{4}-(0[1-9]|1[0-2])$").WithMessage("Tháng hóa đơn phải có định dạng yyyy-MM");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).WithMessage("Số tiền không được âm");
        RuleFor(x => x.DueDate).NotEmpty().WithMessage("Vui lòng chọn hạn thanh toán");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự");
    }
}

public class RecordMeterValidator : AbstractValidator<RecordMeterRequest>
{
    public RecordMeterValidator()
    {
        RuleFor(x => x.OldIndex).GreaterThanOrEqualTo(0).WithMessage("Chỉ số cũ không được âm");
        RuleFor(x => x.NewIndex)
            .GreaterThanOrEqualTo(x => x.OldIndex)
            .WithMessage("Chỉ số mới phải lớn hơn hoặc bằng chỉ số cũ");
        RuleFor(x => x.UnitPrice)
            .GreaterThan(0).WithMessage("Đơn giá phải lớn hơn 0")
            .When(x => x.UnitPrice.HasValue);
    }
}

public class PayInvoiceValidator : AbstractValidator<PayInvoiceRequest>
{
    public PayInvoiceValidator()
    {
        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("Vui lòng chọn phương thức thanh toán")
            .Must(m => m is "VNPAY" or "MoMo" or "BankTransfer" or "QRCode")
            .WithMessage("Phương thức thanh toán không hợp lệ");

        RuleFor(x => x.ReturnUrl)
            .MaximumLength(500).WithMessage("Đường dẫn trả về tối đa 500 ký tự")
            .Must(BeHttpUrl).When(x => !string.IsNullOrWhiteSpace(x.ReturnUrl))
            .WithMessage("Đường dẫn trả về không hợp lệ");
    }

    private static bool BeHttpUrl(string? value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
           (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

public class ConfirmPaymentValidator : AbstractValidator<ConfirmPaymentRequest>
{
    public ConfirmPaymentValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Số tiền thanh toán phải lớn hơn 0");
        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("Vui lòng chọn phương thức thanh toán")
            .Must(m => m is "Cash" or "BankTransfer" or "VNPAY" or "MoMo" or "QRCode")
            .WithMessage("Phương thức thanh toán không hợp lệ");
        RuleFor(x => x.TransactionId).MaximumLength(100).WithMessage("Mã giao dịch tối đa 100 ký tự");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự");
    }
}

public class GenerateMonthlyValidator : AbstractValidator<GenerateMonthlyRequest>
{
    public GenerateMonthlyValidator()
    {
        RuleFor(x => x.BillingMonth)
            .Matches(@"^\d{4}-(0[1-9]|1[0-2])$").WithMessage("Tháng hóa đơn phải có định dạng yyyy-MM")
            .When(x => !string.IsNullOrWhiteSpace(x.BillingMonth));
    }
}
