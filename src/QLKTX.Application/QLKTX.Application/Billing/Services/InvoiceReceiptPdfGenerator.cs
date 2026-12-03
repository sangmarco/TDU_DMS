using System.Globalization;
using QLKTX.Application.Billing.DTOs;
using QLKTX.Core.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QLKTX.Application.Billing.Services;

public class InvoiceReceiptPdfGenerator
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    static InvoiceReceiptPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFont(@"C:\Windows\Fonts\segoeui.ttf");
        RegisterFont(@"C:\Windows\Fonts\segoeuib.ttf");
    }

    private static string FontFamily => File.Exists(@"C:\Windows\Fonts\segoeui.ttf") ? "Segoe UI" : Fonts.Lato;

    public byte[] Generate(InvoiceDto invoice)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily(FontFamily).LineHeight(1.4f));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text("BAN QUẢN LÝ KÝ TÚC XÁ").SemiBold().FontSize(13);
                    col.Item().AlignCenter().Text("HÓA ĐƠN THANH TOÁN / PHIẾU THU")
                        .Bold().FontSize(17);
                    col.Item().PaddingTop(2).AlignCenter().Text($"Số: {invoice.InvoiceCode}").FontSize(11);
                });

                page.Content().PaddingTop(18).Column(col =>
                {
                    col.Spacing(5);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Sinh viên: {invoice.StudentName}");
                        row.RelativeItem().Text($"Mã SV: {invoice.StudentCode ?? "—"}");
                    });
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Lớp: {invoice.StudentClassName ?? "—"}");
                        row.RelativeItem().Text($"Phòng: {invoice.RoomNumber ?? "—"}" +
                            (string.IsNullOrWhiteSpace(invoice.AreaName) ? "" : $" - {invoice.AreaName}"));
                    });
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Loại phí: {invoice.InvoiceTypeName}");
                        row.RelativeItem().Text($"Kỳ thu: {invoice.BillingMonth}");
                    });

                    col.Item().PaddingTop(8).LineHorizontal(0.8f).LineColor(Colors.Grey.Lighten1);

                    foreach (var detail in invoice.Details)
                    {
                        col.Item().Text(detail.Description);
                        col.Item().Row(row =>
                        {
                            row.ConstantItem(140)
                                .Text($"{{ SL: {detail.Quantity:0.##} x {detail.UnitPrice.ToString("N0", Vi)} }}")
                                .FontSize(9).FontColor(Colors.Grey.Darken1);
                            row.RelativeItem().AlignRight().Text($"{detail.Amount.ToString("N0", Vi)} VNĐ");
                        });
                    }

                    if (invoice.Details.Count == 0)
                    {
                        col.Item().Text($"{invoice.InvoiceTypeName} tháng {invoice.BillingMonth}");
                    }

                    col.Item().PaddingTop(8).LineHorizontal(0.8f).LineColor(Colors.Grey.Lighten1);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Tổng tiền hóa đơn:").SemiBold();
                        row.ConstantItem(180).AlignRight().Text($"{invoice.Amount.ToString("N0", Vi)} VNĐ").SemiBold();
                    });
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Đã thanh toán:");
                        row.ConstantItem(180).AlignRight().Text($"{invoice.PaidAmount.ToString("N0", Vi)} VNĐ");
                    });
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Còn lại:");
                        row.ConstantItem(180).AlignRight().Text($"{invoice.RemainingAmount.ToString("N0", Vi)} VNĐ");
                    });

                    col.Item().PaddingTop(10).Row(row =>
                    {
                        row.RelativeItem().Text($"Trạng thái: {invoice.Status.ToDisplayName()}");
                        row.RelativeItem().Text($"Hạn thanh toán: {invoice.DueDate.ToString("dd/MM/yyyy", Vi)}");
                    });

                    if (!string.IsNullOrWhiteSpace(invoice.PaymentMethod))
                    {
                        col.Item().Text($"Phương thức: {invoice.PaymentMethod}");
                    }

                    if (invoice.PaidAt.HasValue)
                    {
                        col.Item().Text($"Thời điểm thanh toán: {invoice.PaidAt.Value:dd/MM/yyyy HH:mm}");
                    }

                    if (!string.IsNullOrWhiteSpace(invoice.TransactionId))
                    {
                        col.Item().Text($"Mã giao dịch: {invoice.TransactionId}");
                    }

                    if (!string.IsNullOrWhiteSpace(invoice.Notes))
                    {
                        col.Item().PaddingTop(4).Text($"Ghi chú: {invoice.Notes}").FontColor(Colors.Grey.Darken2);
                    }

                    col.Item().PaddingTop(26).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Người nộp tiền").SemiBold();
                            c.Item().Text("(Ký, ghi rõ họ tên)").FontSize(9).FontColor(Colors.Grey.Medium);
                            c.Item().Height(60);
                            c.Item().Text(invoice.StudentName);
                        });

                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Người thu tiền").SemiBold();
                            c.Item().Text("(Ký, ghi rõ họ tên)").FontSize(9).FontColor(Colors.Grey.Medium);
                            c.Item().Height(60);
                        });
                    });
                });

                page.Footer().Column(col =>
                {
                    col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);
                    col.Item().PaddingTop(4).Row(row =>
                    {
                        row.RelativeItem()
                            .Text($"Hóa đơn {invoice.InvoiceCode} - in ngày {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC")
                            .FontSize(8).FontColor(Colors.Grey.Medium);
                        row.ConstantItem(120).AlignRight().Text(text =>
                        {
                            text.DefaultTextStyle(x => x.FontSize(8).FontColor(Colors.Grey.Medium));
                            text.Span("Trang ");
                            text.CurrentPageNumber();
                            text.Span("/");
                            text.TotalPages();
                        });
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void RegisterFont(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        using var stream = File.OpenRead(path);
        QuestPDF.Drawing.FontManager.RegisterFont(stream);
    }
}
