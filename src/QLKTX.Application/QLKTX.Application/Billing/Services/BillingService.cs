using System.Globalization;
using FluentValidation;
using Microsoft.Extensions.Options;
using QLKTX.Application.Billing.DTOs;
using QLKTX.Application.Billing.Payments;
using QLKTX.Application.Common.DTOs;
using QLKTX.Application.Notifications.Services;
using QLKTX.Core.Common.Interfaces;
using QLKTX.Core.Entities;

namespace QLKTX.Application.Billing.Services;

public interface IBillingService
{
    Task<IReadOnlyList<InvoiceTypeDto>> GetInvoiceTypesAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<InvoiceDto>> GetPagedAsync(InvoiceFilterRequest filter, CancellationToken cancellationToken = default);
    Task<PagedResult<InvoiceDto>> GetMyAsync(int studentId, InvoiceFilterRequest filter, CancellationToken cancellationToken = default);
    Task<Result<InvoiceDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<InvoiceDto>> CreateAsync(CreateInvoiceRequest request, int adminId, CancellationToken cancellationToken = default);
    Task<Result<GenerateMonthlyResultDto>> GenerateMonthlyAsync(GenerateMonthlyRequest request, int adminId, CancellationToken cancellationToken = default);
    Task<Result<InvoiceDto>> RecordMeterAsync(int id, RecordMeterRequest request, int staffId, CancellationToken cancellationToken = default);
    Task<Result<PaymentInitDto>> PayAsync(int id, int actorId, bool isStaff, PayInvoiceRequest request, CancellationToken cancellationToken = default);
    Task<Result<InvoiceDto>> ConfirmPaymentAsync(int id, ConfirmPaymentRequest request, int staffId, CancellationToken cancellationToken = default);
    Task<Result<PaymentCompletionDto>> CompleteSandboxPaymentAsync(string transactionCode, bool success, CancellationToken cancellationToken = default);
    Task<Result<InvoiceDto>> CancelAsync(int id, string? reason, int staffId, CancellationToken cancellationToken = default);
    Task<InvoiceStatisticsDto> GetStatisticsAsync(string? billingMonth, int? periodId, CancellationToken cancellationToken = default);
    Task<int> MarkOverdueAsync(CancellationToken cancellationToken = default);
}

public class BillingService : IBillingService
{
    private static readonly HashSet<string> MeterTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ELECTRICITY", "WATER"
    };

    private static readonly HashSet<string> MonthlyFixedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "ROOM_FEE", "INTERNET", "SERVICE"
    };

    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private readonly IRepository<Invoice> _invoiceRepository;
    private readonly IRepository<InvoiceDetail> _invoiceDetailRepository;
    private readonly IRepository<InvoiceType> _invoiceTypeRepository;
    private readonly IRepository<PaymentTransaction> _transactionRepository;
    private readonly IRepository<Contract> _contractRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IRepository<Room> _roomRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationDispatcher _notifications;
    private readonly IPaymentGateway _paymentGateway;
    private readonly PaymentOptions _paymentOptions;
    private readonly IValidator<CreateInvoiceRequest> _createValidator;
    private readonly IValidator<RecordMeterRequest> _recordMeterValidator;
    private readonly IValidator<PayInvoiceRequest> _payValidator;
    private readonly IValidator<ConfirmPaymentRequest> _confirmValidator;
    private readonly IValidator<GenerateMonthlyRequest> _generateValidator;

    public BillingService(
        IRepository<Invoice> invoiceRepository,
        IRepository<InvoiceDetail> invoiceDetailRepository,
        IRepository<InvoiceType> invoiceTypeRepository,
        IRepository<PaymentTransaction> transactionRepository,
        IRepository<Contract> contractRepository,
        IRepository<User> userRepository,
        IRepository<Room> roomRepository,
        IUnitOfWork unitOfWork,
        INotificationDispatcher notifications,
        IPaymentGateway paymentGateway,
        IOptions<PaymentOptions> paymentOptions,
        IValidator<CreateInvoiceRequest> createValidator,
        IValidator<RecordMeterRequest> recordMeterValidator,
        IValidator<PayInvoiceRequest> payValidator,
        IValidator<ConfirmPaymentRequest> confirmValidator,
        IValidator<GenerateMonthlyRequest> generateValidator)
    {
        _invoiceRepository = invoiceRepository;
        _invoiceDetailRepository = invoiceDetailRepository;
        _invoiceTypeRepository = invoiceTypeRepository;
        _transactionRepository = transactionRepository;
        _contractRepository = contractRepository;
        _userRepository = userRepository;
        _roomRepository = roomRepository;
        _unitOfWork = unitOfWork;
        _notifications = notifications;
        _paymentGateway = paymentGateway;
        _paymentOptions = paymentOptions.Value;
        _createValidator = createValidator;
        _recordMeterValidator = recordMeterValidator;
        _payValidator = payValidator;
        _confirmValidator = confirmValidator;
        _generateValidator = generateValidator;
    }

    public async Task<IReadOnlyList<InvoiceTypeDto>> GetInvoiceTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = await _invoiceTypeRepository.GetAllAsync(cancellationToken);
        return types
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .Select(t => new InvoiceTypeDto
            {
                Id = t.Id,
                Code = t.Code,
                Name = t.Name,
                Unit = t.Unit,
                DefaultPrice = t.DefaultPrice,
                IsRecurring = t.IsRecurring,
                SortOrder = t.SortOrder
            })
            .ToList();
    }

    public async Task<PagedResult<InvoiceDto>> GetPagedAsync(InvoiceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var (items, total) = await QueryPagedAsync(filter, filter.StudentId, page, pageSize, cancellationToken);
        return new PagedResult<InvoiceDto>(items.Select(MapToDto).ToList(), total, page, pageSize);
    }

    public async Task<PagedResult<InvoiceDto>> GetMyAsync(int studentId, InvoiceFilterRequest filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var (items, total) = await QueryPagedAsync(filter, studentId, page, pageSize, cancellationToken);
        return new PagedResult<InvoiceDto>(items.Select(MapToDto).ToList(), total, page, pageSize);
    }

    public async Task<Result<InvoiceDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await FindInvoiceAsync(id, cancellationToken);
        return invoice == null
            ? Result<InvoiceDto>.Failure("Hóa đơn không tồn tại", "INVOICE_NOT_FOUND")
            : Result<InvoiceDto>.Success(MapToDto(invoice));
    }

    public async Task<Result<InvoiceDto>> CreateAsync(CreateInvoiceRequest request, int adminId, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_createValidator, request);
        if (validationError != null)
        {
            return Result<InvoiceDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var student = await _userRepository.GetByIdAsync(request.StudentId, cancellationToken);
        if (student == null || student.IsDeleted)
        {
            return Result<InvoiceDto>.Failure("Sinh viên không tồn tại", "STUDENT_NOT_FOUND");
        }

        var invoiceType = await _invoiceTypeRepository.GetByIdAsync(request.InvoiceTypeId, cancellationToken);
        if (invoiceType == null)
        {
            return Result<InvoiceDto>.Failure("Loại hóa đơn không tồn tại", "INVOICE_TYPE_NOT_FOUND");
        }

        int? roomId = request.RoomId;
        if (request.ContractId.HasValue)
        {
            var contract = await _contractRepository.GetByIdAsync(request.ContractId.Value, cancellationToken);
            if (contract == null)
            {
                return Result<InvoiceDto>.Failure("Hợp đồng không tồn tại", "CONTRACT_NOT_FOUND");
            }

            if (contract.StudentId != request.StudentId)
            {
                return Result<InvoiceDto>.Failure("Hợp đồng không thuộc sinh viên đã chọn", "CONTRACT_STUDENT_MISMATCH");
            }

            roomId ??= contract.RoomId;
        }

        if (roomId.HasValue)
        {
            var room = await _roomRepository.GetByIdAsync(roomId.Value, cancellationToken);
            if (room == null)
            {
                return Result<InvoiceDto>.Failure("Phòng không tồn tại", "ROOM_NOT_FOUND");
            }
        }

        var isMeterType = MeterTypes.Contains(invoiceType.Code);
        if (request.Amount <= 0 && !isMeterType)
        {
            return Result<InvoiceDto>.Failure("Số tiền hóa đơn phải lớn hơn 0", "INVALID_AMOUNT");
        }

        if (request.ContractId.HasValue)
        {
            var existing = await _invoiceRepository.FirstOrDefaultAsync(
                i => i.ContractId == request.ContractId &&
                     i.InvoiceTypeId == request.InvoiceTypeId &&
                     i.BillingMonth == request.BillingMonth,
                cancellationToken);

            if (existing != null)
            {
                return Result<InvoiceDto>.Failure(
                    $"Đã có hóa đơn {existing.InvoiceCode} cho hợp đồng này trong tháng {request.BillingMonth}",
                    "INVOICE_EXISTS");
            }
        }

        var (prefix, sequence) = await GetInvoiceCodeSequenceAsync(cancellationToken);
        var invoice = new Invoice
        {
            InvoiceCode = $"{prefix}{sequence + 1:0000}",
            StudentId = request.StudentId,
            RoomId = roomId,
            ContractId = request.ContractId,
            InvoiceTypeId = invoiceType.Id,
            BillingMonth = request.BillingMonth,
            Amount = request.Amount,
            Status = InvoiceStatus.Unpaid,
            DueDate = NormalizeToUtc(request.DueDate).Date,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedBy = adminId
        };

        if (request.ContractId.HasValue)
        {
            var contract = await _contractRepository.GetByIdAsync(request.ContractId.Value, cancellationToken);
            invoice.RegistrationPeriodId = contract?.RegistrationPeriodId;
        }

        await _invoiceRepository.AddAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await FindInvoiceAsync(invoice.Id, cancellationToken);
        return Result<InvoiceDto>.Success(MapToDto(created!));
    }

    public async Task<Result<GenerateMonthlyResultDto>> GenerateMonthlyAsync(
        GenerateMonthlyRequest request, int adminId, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_generateValidator, request);
        if (validationError != null)
        {
            return Result<GenerateMonthlyResultDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var billingMonth = string.IsNullOrWhiteSpace(request.BillingMonth)
            ? DateTime.UtcNow.ToString("yyyy-MM")
            : request.BillingMonth;

        if (!DateTime.TryParseExact($"{billingMonth}-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var monthStart))
        {
            return Result<GenerateMonthlyResultDto>.Failure(
                "Tháng hóa đơn không hợp lệ", "INVALID_BILLING_MONTH");
        }

        monthStart = DateTime.SpecifyKind(monthStart, DateTimeKind.Utc);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var dueDate = new DateTime(monthStart.Year, monthStart.Month, 1, 0, 0, 0, DateTimeKind.Utc)
            .AddMonths(1).AddDays(9);

        var overdueMarked = await MarkOverdueInternalAsync(cancellationToken);

        var contracts = await _contractRepository.GetAllAsync(
            c => c.Status == ContractStatus.Active &&
                 c.StartDate <= monthEnd &&
                 c.EndDate >= monthStart,
            cancellationToken);

        var types = await _invoiceTypeRepository.GetAllAsync(cancellationToken);
        var roomFeeType = types.FirstOrDefault(t => t.Code == "ROOM_FEE");
        if (roomFeeType == null)
        {
            return Result<GenerateMonthlyResultDto>.Failure(
                "Chưa cấu hình loại hóa đơn ROOM_FEE", "INVOICE_TYPE_NOT_FOUND");
        }

        var recurringTypes = types.Where(t => t.IsRecurring).ToList();
        var existingInvoices = await _invoiceRepository.GetAllAsync(
            i => i.BillingMonth == billingMonth, cancellationToken);

        var existingKeys = existingInvoices
            .Where(i => i.ContractId.HasValue)
            .Select(i => (ContractId: i.ContractId!.Value, i.InvoiceTypeId))
            .ToHashSet();

        var (prefix, sequence) = await GetInvoiceCodeSequenceAsync(cancellationToken);
        var created = new List<Invoice>();
        var skipped = new List<string>();
        var notifiedStudents = new HashSet<int>();
        var totalAmount = 0m;

        foreach (var contract in contracts)
        {
            var contractInvoices = new List<Invoice>();
            var anySkipped = false;

            foreach (var type in recurringTypes)
            {
                if (existingKeys.Contains((contract.Id, type.Id)))
                {
                    anySkipped = true;
                    continue;
                }

                decimal amount;
                string notes;

                if (type.Id == roomFeeType.Id)
                {
                    amount = contract.MonthlyRent;
                    notes = $"Tiền thuê tháng {monthStart:MM/yyyy} - HĐ {contract.ContractCode}";
                }
                else if (MeterTypes.Contains(type.Code))
                {
                    amount = 0;
                    notes = $"Chờ ghi chỉ số {type.Name.ToLowerInvariant()} tháng {monthStart:MM/yyyy}";
                }
                else if (MonthlyFixedTypes.Contains(type.Code))
                {
                    amount = type.DefaultPrice;
                    notes = $"{type.Name} tháng {monthStart:MM/yyyy} - HĐ {contract.ContractCode}";
                }
                else
                {
                    continue;
                }

                if (amount <= 0 && !MeterTypes.Contains(type.Code))
                {
                    anySkipped = true;
                    continue;
                }

                sequence += 1;
                var invoice = new Invoice
                {
                    InvoiceCode = $"{prefix}{sequence:0000}",
                    StudentId = contract.StudentId,
                    RoomId = contract.RoomId,
                    ContractId = contract.Id,
                    InvoiceTypeId = type.Id,
                    RegistrationPeriodId = contract.RegistrationPeriodId,
                    BillingMonth = billingMonth,
                    Amount = amount,
                    Status = InvoiceStatus.Unpaid,
                    DueDate = dueDate,
                    Notes = notes,
                    CreatedBy = adminId
                };

                await _invoiceRepository.AddAsync(invoice, cancellationToken);
                created.Add(invoice);
                contractInvoices.Add(invoice);
                totalAmount += amount;
            }

            if (contractInvoices.Count > 0 && notifiedStudents.Add(contract.StudentId))
            {
                var payable = contractInvoices.Where(i => i.Amount > 0).ToList();
                var message = payable.Count == 0
                    ? $"Hóa đơn tháng {monthStart:MM/yyyy} đã được phát hành. Vui lòng theo dõi chỉ số điện nước."
                    : $"Hóa đơn tháng {monthStart:MM/yyyy} đã được phát hành gồm {payable.Count} khoản, " +
                      $"tổng {payable.Sum(i => i.Amount).ToString("N0", Vi)} VNĐ. " +
                      $"Hạn thanh toán {dueDate:dd/MM/yyyy}.";

                await _notifications.SendAsync(
                    contract.StudentId,
                    "Hóa đơn tháng mới",
                    message,
                    NotificationType.InvoiceDue,
                    contractInvoices[0].Id, "Invoice", cancellationToken);
            }
            else if (anySkipped && contractInvoices.Count == 0)
            {
                skipped.Add(contract.ContractCode);
            }
        }

        if (created.Count > 0 || overdueMarked > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<GenerateMonthlyResultDto>.Success(new GenerateMonthlyResultDto
        {
            BillingMonth = billingMonth,
            InvoicesCreated = created.Count,
            StudentsNotified = notifiedStudents.Count,
            OverdueMarked = overdueMarked,
            TotalAmount = totalAmount,
            SkippedContracts = skipped
        });
    }

    public async Task<Result<InvoiceDto>> RecordMeterAsync(
        int id, RecordMeterRequest request, int staffId, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_recordMeterValidator, request);
        if (validationError != null)
        {
            return Result<InvoiceDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var invoice = await FindInvoiceAsync(id, cancellationToken);
        if (invoice == null)
        {
            return Result<InvoiceDto>.Failure("Hóa đơn không tồn tại", "INVOICE_NOT_FOUND");
        }

        if (!MeterTypes.Contains(invoice.InvoiceType.Code))
        {
            return Result<InvoiceDto>.Failure(
                $"Hóa đơn {invoice.InvoiceCode} không phải loại điện/nước", "INVALID_INVOICE_TYPE");
        }

        if (invoice.Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled)
        {
            return Result<InvoiceDto>.Failure(
                $"Không thể ghi chỉ số cho hóa đơn ở trạng thái '{invoice.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        if (invoice.PaidAmount > 0)
        {
            return Result<InvoiceDto>.Failure(
                "Hóa đơn đã có thanh toán, không thể ghi lại chỉ số", "METER_LOCKED");
        }

        var quantity = request.NewIndex - request.OldIndex;
        if (quantity <= 0)
        {
            return Result<InvoiceDto>.Failure(
                "Chỉ số mới phải lớn hơn chỉ số cũ", "INVALID_METER_READING");
        }

        var unitPrice = request.UnitPrice ?? invoice.InvoiceType.DefaultPrice;
        if (unitPrice <= 0)
        {
            return Result<InvoiceDto>.Failure("Chưa xác định được đơn giá", "INVALID_UNIT_PRICE");
        }

        var amount = quantity * unitPrice;
        var now = DateTime.UtcNow;
        var detail = invoice.Details.FirstOrDefault();

        if (detail == null)
        {
            detail = new InvoiceDetail
            {
                InvoiceId = invoice.Id,
                Description = $"{invoice.InvoiceType.Name} ({request.OldIndex:0.##} → {request.NewIndex:0.##} {invoice.InvoiceType.Unit})",
                Quantity = quantity,
                UnitPrice = unitPrice,
                Amount = amount,
                OldIndex = request.OldIndex,
                NewIndex = request.NewIndex,
                RecordedAt = now,
                RecordedBy = staffId
            };
            await _invoiceDetailRepository.AddAsync(detail, cancellationToken);
        }
        else
        {
            detail.Description = $"{invoice.InvoiceType.Name} ({request.OldIndex:0.##} → {request.NewIndex:0.##} {invoice.InvoiceType.Unit})";
            detail.Quantity = quantity;
            detail.UnitPrice = unitPrice;
            detail.Amount = amount;
            detail.OldIndex = request.OldIndex;
            detail.NewIndex = request.NewIndex;
            detail.RecordedAt = now;
            detail.RecordedBy = staffId;
            await _invoiceDetailRepository.UpdateAsync(detail, cancellationToken);
        }

        invoice.Amount = amount;
        invoice.UpdatedAt = now;
        await _invoiceRepository.UpdateAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await FindInvoiceAsync(invoice.Id, cancellationToken);
        return Result<InvoiceDto>.Success(MapToDto(updated!));
    }

    public async Task<Result<PaymentInitDto>> PayAsync(
        int id, int actorId, bool isStaff, PayInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_payValidator, request);
        if (validationError != null)
        {
            return Result<PaymentInitDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        if (!_paymentOptions.SandboxEnabled && _paymentGateway.Name == "Sandbox")
        {
            return Result<PaymentInitDto>.Failure(
                "Cổng thanh toán trực tuyến chưa được cấu hình", "PAYMENT_UNAVAILABLE");
        }

        var invoice = await FindInvoiceAsync(id, cancellationToken);
        if (invoice == null)
        {
            return Result<PaymentInitDto>.Failure("Hóa đơn không tồn tại", "INVOICE_NOT_FOUND");
        }

        if (!isStaff && invoice.StudentId != actorId)
        {
            return Result<PaymentInitDto>.Failure("Bạn không có quyền thanh toán hóa đơn này", "FORBIDDEN");
        }

        if (!invoice.Status.IsPayable())
        {
            return Result<PaymentInitDto>.Failure(
                $"Hóa đơn ở trạng thái '{invoice.Status.ToDisplayName()}', không thể thanh toán", "INVALID_STATUS");
        }

        if (invoice.Amount <= 0)
        {
            return Result<PaymentInitDto>.Failure(
                "Hóa đơn chưa có số tiền (có thể chưa ghi chỉ số điện/nước)", "INVOICE_NOT_PAYABLE");
        }

        var remaining = invoice.Amount - invoice.PaidAmount;
        if (remaining <= 0)
        {
            return Result<PaymentInitDto>.Failure("Hóa đơn đã được thanh toán đủ", "INVOICE_ALREADY_PAID");
        }

        PaymentInitResult init;
        try
        {
            init = await _paymentGateway.InitiateAsync(new PaymentInitRequest
            {
                InvoiceId = invoice.Id,
                InvoiceCode = invoice.InvoiceCode,
                Amount = remaining,
                PaymentMethod = request.PaymentMethod,
                ReturnUrl = request.ReturnUrl
            }, cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return Result<PaymentInitDto>.Failure(ex.Message, "PAYMENT_UNAVAILABLE");
        }

        var transaction = new PaymentTransaction
        {
            InvoiceId = invoice.Id,
            TransactionCode = init.TransactionCode,
            Amount = remaining,
            PaymentMethod = request.PaymentMethod,
            Status = PaymentTransactionStatus.Pending,
            PaymentUrl = init.PaymentUrl,
            ReturnUrl = request.ReturnUrl,
            CreatedBy = actorId
        };

        await _transactionRepository.AddAsync(transaction, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<PaymentInitDto>.Success(new PaymentInitDto
        {
            InvoiceId = invoice.Id,
            InvoiceCode = invoice.InvoiceCode,
            TransactionCode = init.TransactionCode,
            Amount = remaining,
            PaymentMethod = request.PaymentMethod,
            PaymentUrl = init.PaymentUrl,
            ReturnUrl = request.ReturnUrl
        });
    }

    public async Task<Result<InvoiceDto>> ConfirmPaymentAsync(
        int id, ConfirmPaymentRequest request, int staffId, CancellationToken cancellationToken = default)
    {
        var validationError = GetValidationError(_confirmValidator, request);
        if (validationError != null)
        {
            return Result<InvoiceDto>.Failure(validationError, "VALIDATION_ERROR");
        }

        var invoice = await FindInvoiceAsync(id, cancellationToken);
        if (invoice == null)
        {
            return Result<InvoiceDto>.Failure("Hóa đơn không tồn tại", "INVOICE_NOT_FOUND");
        }

        if (!invoice.Status.IsPayable())
        {
            return Result<InvoiceDto>.Failure(
                $"Hóa đơn ở trạng thái '{invoice.Status.ToDisplayName()}', không thể thanh toán", "INVALID_STATUS");
        }

        var remaining = invoice.Amount - invoice.PaidAmount;
        if (remaining <= 0)
        {
            return Result<InvoiceDto>.Failure("Hóa đơn đã được thanh toán đủ", "INVOICE_ALREADY_PAID");
        }

        if (request.Amount > remaining)
        {
            return Result<InvoiceDto>.Failure(
                $"Số tiền vượt quá số còn lại ({remaining.ToString("N0", Vi)} VNĐ)", "AMOUNT_EXCEEDS_REMAINING");
        }

        var now = DateTime.UtcNow;
        invoice.PaidAmount += request.Amount;
        invoice.PaidAt = now;
        invoice.PaymentMethod = request.PaymentMethod;
        invoice.TransactionId = string.IsNullOrWhiteSpace(request.TransactionId)
            ? $"MN{now:yyyyMMddHHmmss}"
            : request.TransactionId.Trim();
        invoice.Status = invoice.PaidAmount >= invoice.Amount ? InvoiceStatus.Paid : InvoiceStatus.Partial;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            invoice.Notes = string.IsNullOrWhiteSpace(invoice.Notes)
                ? request.Notes.Trim()
                : $"{invoice.Notes} | {request.Notes.Trim()}";
        }

        invoice.UpdatedBy = staffId;
        await _invoiceRepository.UpdateAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            invoice.StudentId,
            invoice.Status == InvoiceStatus.Paid ? "Đã thanh toán hóa đơn" : "Thanh toán một phần",
            $"Hóa đơn {invoice.InvoiceCode} đã ghi nhận {request.Amount.ToString("N0", Vi)} VNĐ " +
            $"({request.PaymentMethod}). Còn lại {(invoice.Amount - invoice.PaidAmount).ToString("N0", Vi)} VNĐ.",
            NotificationType.InvoicePaid,
            invoice.Id, "Invoice", cancellationToken);

        var updated = await FindInvoiceAsync(invoice.Id, cancellationToken);
        return Result<InvoiceDto>.Success(MapToDto(updated!));
    }

    public async Task<Result<PaymentCompletionDto>> CompleteSandboxPaymentAsync(
        string transactionCode, bool success, CancellationToken cancellationToken = default)
    {
        var transaction = await _transactionRepository.FirstOrDefaultAsync(
            t => t.TransactionCode == transactionCode, cancellationToken);

        if (transaction == null)
        {
            return Result<PaymentCompletionDto>.Failure("Giao dịch không tồn tại", "TRANSACTION_NOT_FOUND");
        }

        if (transaction.Status != PaymentTransactionStatus.Pending)
        {
            return Result<PaymentCompletionDto>.Failure(
                $"Giao dịch đã ở trạng thái '{transaction.Status.ToDisplayName()}'", "TRANSACTION_COMPLETED");
        }

        var invoice = await FindInvoiceAsync(transaction.InvoiceId, cancellationToken);
        if (invoice == null)
        {
            return Result<PaymentCompletionDto>.Failure("Hóa đơn không tồn tại", "INVOICE_NOT_FOUND");
        }

        var now = DateTime.UtcNow;

        if (!success)
        {
            transaction.Status = PaymentTransactionStatus.Cancelled;
            transaction.CompletedAt = now;
            transaction.ProviderResponse = "sandbox:cancelled";
            await _transactionRepository.UpdateAsync(transaction, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<PaymentCompletionDto>.Success(new PaymentCompletionDto
            {
                Success = false,
                InvoiceId = invoice.Id,
                InvoiceCode = invoice.InvoiceCode,
                TransactionCode = transaction.TransactionCode,
                Status = invoice.Status,
                Amount = invoice.Amount,
                PaidAmount = invoice.PaidAmount,
                ReturnUrl = transaction.ReturnUrl,
                Message = "Giao dịch đã bị hủy"
            });
        }

        if (!invoice.Status.IsPayable())
        {
            transaction.Status = PaymentTransactionStatus.Failed;
            transaction.CompletedAt = now;
            transaction.ProviderResponse = "sandbox:invoice_not_payable";
            await _transactionRepository.UpdateAsync(transaction, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<PaymentCompletionDto>.Failure(
                $"Hóa đơn ở trạng thái '{invoice.Status.ToDisplayName()}'", "INVALID_STATUS");
        }

        transaction.Status = PaymentTransactionStatus.Succeeded;
        transaction.CompletedAt = now;
        transaction.ProviderResponse = "sandbox:success";

        invoice.PaidAmount = Math.Min(invoice.Amount, invoice.PaidAmount + transaction.Amount);
        invoice.PaidAt = now;
        invoice.PaymentMethod = transaction.PaymentMethod;
        invoice.TransactionId = transaction.TransactionCode;
        invoice.Status = invoice.PaidAmount >= invoice.Amount ? InvoiceStatus.Paid : InvoiceStatus.Partial;

        await _transactionRepository.UpdateAsync(transaction, cancellationToken);
        await _invoiceRepository.UpdateAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            invoice.StudentId,
            "Thanh toán thành công",
            $"Hóa đơn {invoice.InvoiceCode} đã được thanh toán {transaction.Amount.ToString("N0", Vi)} VNĐ " +
            $"qua {transaction.PaymentMethod}.",
            NotificationType.InvoicePaid,
            invoice.Id, "Invoice", cancellationToken);

        return Result<PaymentCompletionDto>.Success(new PaymentCompletionDto
        {
            Success = true,
            InvoiceId = invoice.Id,
            InvoiceCode = invoice.InvoiceCode,
            TransactionCode = transaction.TransactionCode,
            Status = invoice.Status,
            Amount = invoice.Amount,
            PaidAmount = invoice.PaidAmount,
            ReturnUrl = transaction.ReturnUrl,
            Message = "Thanh toán thành công"
        });
    }

    public async Task<Result<InvoiceDto>> CancelAsync(
        int id, string? reason, int staffId, CancellationToken cancellationToken = default)
    {
        var invoice = await FindInvoiceAsync(id, cancellationToken);
        if (invoice == null)
        {
            return Result<InvoiceDto>.Failure("Hóa đơn không tồn tại", "INVOICE_NOT_FOUND");
        }

        if (invoice.Status == InvoiceStatus.Cancelled)
        {
            return Result<InvoiceDto>.Failure("Hóa đơn đã bị hủy", "INVALID_STATUS");
        }

        if (invoice.Status == InvoiceStatus.Paid || invoice.PaidAmount > 0)
        {
            return Result<InvoiceDto>.Failure(
                "Hóa đơn đã có thanh toán, không thể hủy", "INVOICE_HAS_PAYMENT");
        }

        invoice.Status = InvoiceStatus.Cancelled;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            var trimmed = reason.Trim();
            if (trimmed.Length > 500)
            {
                trimmed = trimmed[..500];
            }

            invoice.Notes = string.IsNullOrWhiteSpace(invoice.Notes)
                ? $"Hủy: {trimmed}"
                : $"{invoice.Notes} | Hủy: {trimmed}";
        }

        invoice.UpdatedBy = staffId;
        await _invoiceRepository.UpdateAsync(invoice, cancellationToken);

        foreach (var pending in invoice.Transactions.Where(t => t.Status == PaymentTransactionStatus.Pending))
        {
            pending.Status = PaymentTransactionStatus.Cancelled;
            pending.CompletedAt = DateTime.UtcNow;
            await _transactionRepository.UpdateAsync(pending, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.SendAsync(
            invoice.StudentId,
            "Hóa đơn bị hủy",
            $"Hóa đơn {invoice.InvoiceCode} đã bị hủy" +
            (string.IsNullOrWhiteSpace(reason) ? "." : $". Lý do: {reason.Trim()}"),
            NotificationType.Warning,
            invoice.Id, "Invoice", cancellationToken);

        var updated = await FindInvoiceAsync(invoice.Id, cancellationToken);
        return Result<InvoiceDto>.Success(MapToDto(updated!));
    }

    public async Task<InvoiceStatisticsDto> GetStatisticsAsync(
        string? billingMonth, int? periodId, CancellationToken cancellationToken = default)
    {
        var invoices = await _invoiceRepository.GetAllAsync(
            new InvoiceStatisticsSpecification(billingMonth, periodId), cancellationToken);

        var result = new InvoiceStatisticsDto
        {
            BillingMonth = billingMonth,
            PeriodId = periodId,
            TotalInvoices = invoices.Count,
            TotalBilled = invoices.Sum(i => i.Amount),
            TotalCollected = invoices.Sum(i => i.PaidAmount),
            OverdueCount = invoices.Count(i => i.Status == InvoiceStatus.Overdue),
            OverdueAmount = invoices.Where(i => i.Status == InvoiceStatus.Overdue).Sum(i => i.Amount - i.PaidAmount),
            UnpaidCount = invoices.Count(i => i.Status == InvoiceStatus.Unpaid),
            PartialCount = invoices.Count(i => i.Status == InvoiceStatus.Partial),
            PaidCount = invoices.Count(i => i.Status == InvoiceStatus.Paid)
        };

        result.TotalOutstanding = result.TotalBilled - result.TotalCollected;

        result.ByType = invoices
            .GroupBy(i => new { i.InvoiceTypeId, Name = i.InvoiceType?.Name ?? "Khác" })
            .Select(g => new InvoiceTypeStatisticsDto
            {
                InvoiceTypeId = g.Key.InvoiceTypeId,
                InvoiceTypeName = g.Key.Name,
                InvoiceCount = g.Count(),
                TotalBilled = g.Sum(i => i.Amount),
                TotalCollected = g.Sum(i => i.PaidAmount)
            })
            .OrderByDescending(t => t.TotalBilled)
            .ToList();

        return result;
    }

    public async Task<int> MarkOverdueAsync(CancellationToken cancellationToken = default)
    {
        var count = await MarkOverdueInternalAsync(cancellationToken);
        if (count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return count;
    }

    private async Task<int> MarkOverdueInternalAsync(CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var invoices = await _invoiceRepository.GetAllAsync(
            i => i.Amount > 0 &&
                 i.PaidAmount < i.Amount &&
                 i.DueDate < today &&
                 (i.Status == InvoiceStatus.Unpaid || i.Status == InvoiceStatus.Partial),
            cancellationToken);

        foreach (var invoice in invoices)
        {
            invoice.Status = InvoiceStatus.Overdue;
            invoice.UpdatedAt = DateTime.UtcNow;
            await _invoiceRepository.UpdateAsync(invoice, cancellationToken);
        }

        return invoices.Count;
    }

    private async Task<(IReadOnlyList<Invoice> Items, int Total)> QueryPagedAsync(
        InvoiceFilterRequest filter, int? forcedStudentId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var specification = new BillingInvoiceSpecification(
            studentId: forcedStudentId ?? filter.StudentId,
            roomId: filter.RoomId,
            invoiceTypeId: filter.InvoiceTypeId,
            status: filter.Status,
            periodId: filter.PeriodId,
            billingMonth: string.IsNullOrWhiteSpace(filter.BillingMonth) ? null : filter.BillingMonth,
            overdueOnly: filter.OverdueOnly,
            search: filter.Search);

        return await _invoiceRepository.GetPagedAsync(specification, page, pageSize, cancellationToken);
    }

    private async Task<Invoice?> FindInvoiceAsync(int id, CancellationToken cancellationToken)
    {
        var invoices = await _invoiceRepository.GetAllAsync(
            new BillingInvoiceSpecification(id: id), cancellationToken);
        return invoices.FirstOrDefault();
    }

    private async Task<(string Prefix, int Sequence)> GetInvoiceCodeSequenceAsync(CancellationToken cancellationToken)
    {
        var prefix = $"PT{DateTime.UtcNow.Year}";
        var codes = await _invoiceRepository.GetAllAsync(
            i => i.InvoiceCode.StartsWith(prefix), cancellationToken);

        var max = codes
            .Select(i => int.TryParse(i.InvoiceCode[prefix.Length..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return (prefix, max);
    }

    private static DateTime NormalizeToUtc(DateTime value)
        => value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

    private static string? GetValidationError<T>(IValidator<T> validator, T request)
    {
        var result = validator.Validate(request);
        return result.IsValid ? null : string.Join("; ", result.Errors.Select(e => e.ErrorMessage));
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        var today = DateTime.UtcNow.Date;
        var overdue = invoice.Status == InvoiceStatus.Overdue ||
                      (invoice.Status is InvoiceStatus.Unpaid or InvoiceStatus.Partial &&
                       invoice.Amount > 0 && invoice.DueDate < today);

        return new InvoiceDto
        {
            Id = invoice.Id,
            InvoiceCode = invoice.InvoiceCode,
            StudentId = invoice.StudentId,
            StudentName = invoice.Student?.FullName ?? string.Empty,
            StudentCode = invoice.Student?.StudentCode,
            StudentEmail = invoice.Student?.Email ?? string.Empty,
            StudentClassName = invoice.Student?.ClassName,
            RoomId = invoice.RoomId,
            RoomNumber = invoice.Room?.RoomNumber,
            AreaName = invoice.Room?.Area?.Name,
            ContractId = invoice.ContractId,
            ContractCode = invoice.Contract?.ContractCode,
            InvoiceTypeId = invoice.InvoiceTypeId,
            InvoiceTypeCode = invoice.InvoiceType?.Code ?? string.Empty,
            InvoiceTypeName = invoice.InvoiceType?.Name ?? string.Empty,
            InvoiceTypeUnit = invoice.InvoiceType?.Unit ?? string.Empty,
            RegistrationPeriodId = invoice.RegistrationPeriodId,
            PeriodName = invoice.RegistrationPeriod?.Name,
            BillingMonth = invoice.BillingMonth,
            Amount = invoice.Amount,
            PaidAmount = invoice.PaidAmount,
            Status = invoice.Status,
            IsOverdue = overdue,
            DueDate = invoice.DueDate,
            PaidAt = invoice.PaidAt,
            PaymentMethod = invoice.PaymentMethod,
            TransactionId = invoice.TransactionId,
            Notes = invoice.Notes,
            HasMeterReading = invoice.Details.Any(d => d.NewIndex.HasValue),
            CreatedAt = invoice.CreatedAt,
            Details = invoice.Details
                .OrderBy(d => d.Id)
                .Select(d => new InvoiceDetailDto
                {
                    Id = d.Id,
                    Description = d.Description,
                    Quantity = d.Quantity,
                    UnitPrice = d.UnitPrice,
                    Amount = d.Amount,
                    OldIndex = d.OldIndex,
                    NewIndex = d.NewIndex,
                    RecordedAt = d.RecordedAt,
                    RecordedByName = d.Recorder?.FullName
                })
                .ToList(),
            Transactions = invoice.Transactions
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new PaymentTransactionDto
                {
                    Id = t.Id,
                    TransactionCode = t.TransactionCode,
                    Amount = t.Amount,
                    PaymentMethod = t.PaymentMethod,
                    Status = t.Status,
                    CompletedAt = t.CompletedAt,
                    CreatedAt = t.CreatedAt
                })
                .ToList()
        };
    }

    private sealed class BillingInvoiceSpecification : BaseSpecification<Invoice>
    {
        public BillingInvoiceSpecification(
            int? id = null,
            int? studentId = null,
            int? roomId = null,
            int? invoiceTypeId = null,
            InvoiceStatus? status = null,
            int? periodId = null,
            string? billingMonth = null,
            bool overdueOnly = false,
            string? search = null)
        {
            var term = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
            var today = DateTime.UtcNow.Date;

            AddCriteria(i =>
                (id == null || i.Id == id) &&
                (studentId == null || i.StudentId == studentId) &&
                (roomId == null || i.RoomId == roomId) &&
                (invoiceTypeId == null || i.InvoiceTypeId == invoiceTypeId) &&
                (status == null || i.Status == status) &&
                (periodId == null || i.RegistrationPeriodId == periodId) &&
                (billingMonth == null || i.BillingMonth == billingMonth) &&
                (!overdueOnly ||
                 i.Status == InvoiceStatus.Overdue ||
                 ((i.Status == InvoiceStatus.Unpaid || i.Status == InvoiceStatus.Partial) &&
                  i.Amount > 0 && i.DueDate < today)) &&
                (term == null ||
                 i.InvoiceCode.Contains(term) ||
                 i.Student.FullName.Contains(term) ||
                 (i.Student.StudentCode != null && i.Student.StudentCode.Contains(term)) ||
                 (i.Room != null && i.Room.RoomNumber.Contains(term))));

            AddInclude(i => i.Student);
            AddInclude(i => i.Room!);
            AddInclude("Room.Area");
            AddInclude(i => i.Contract!);
            AddInclude(i => i.InvoiceType);
            AddInclude(i => i.RegistrationPeriod!);
            AddInclude("Details.Recorder");
            AddInclude(i => i.Transactions);
            ApplyOrderByDescending(i => i.CreatedAt);
        }
    }

    private sealed class InvoiceStatisticsSpecification : BaseSpecification<Invoice>
    {
        public InvoiceStatisticsSpecification(string? billingMonth, int? periodId)
        {
            AddCriteria(i =>
                i.Status != InvoiceStatus.Cancelled &&
                (billingMonth == null || i.BillingMonth == billingMonth) &&
                (periodId == null || i.RegistrationPeriodId == periodId));

            AddInclude(i => i.InvoiceType);
        }
    }
}
