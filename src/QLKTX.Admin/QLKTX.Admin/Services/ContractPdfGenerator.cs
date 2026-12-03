using System.Globalization;
using QLKTX.Application.Contracts.DTOs;
using QLKTX.Core.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QLKTX.Admin.Services;

public class ContractPdfGenerator
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    static ContractPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFont(@"C:\Windows\Fonts\segoeui.ttf");
        RegisterFont(@"C:\Windows\Fonts\segoeuib.ttf");
    }

    private static string FontFamily => File.Exists(@"C:\Windows\Fonts\segoeui.ttf") ? "Segoe UI" : Fonts.Lato;

    public byte[] Generate(ContractDto contract)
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
                    col.Item().AlignCenter().Text("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM")
                        .SemiBold().FontSize(13);
                    col.Item().AlignCenter().Text("Độc lập - Tự do - Hạnh phúc").SemiBold().FontSize(12);
                    col.Item().PaddingTop(2).AlignCenter().Text("-------------------");
                    col.Item().PaddingTop(14).AlignCenter().Text("HỢP ĐỒNG THUÊ PHÒNG KÝ TÚC XÁ")
                        .Bold().FontSize(17);
                    col.Item().AlignCenter().Text($"Số: {contract.ContractCode}").FontSize(11);
                });

                page.Content().PaddingTop(16).Column(col =>
                {
                    col.Spacing(6);

                    col.Item().Text($"Căn cứ Bộ luật Dân sự nước Cộng hòa xã hội chủ nghĩa Việt Nam;");
                    col.Item().Text("Căn cứ nội quy quản lý và sử dụng ký túc xá của Nhà trường;");
                    col.Item().Text("Hôm nay, hai bên gồm:");

                    col.Item().PaddingTop(6).Text("BÊN A (Bên cho thuê): BAN QUẢN LÝ KÝ TÚC XÁ").SemiBold();
                    col.Item().Text("Đại diện: Ban quản lý ký túc xá");

                    col.Item().PaddingTop(6).Text("BÊN B (Bên thuê):").SemiBold();
                    col.Item().Text($"Họ và tên sinh viên: {contract.StudentName}");
                    col.Item().Text($"Mã số sinh viên: {contract.StudentCode ?? "—"}");
                    if (!string.IsNullOrWhiteSpace(contract.StudentClassName))
                    {
                        col.Item().Text($"Lớp: {contract.StudentClassName}");
                    }

                    col.Item().Text($"Email: {contract.StudentEmail}");
                    if (!string.IsNullOrWhiteSpace(contract.StudentPhone))
                    {
                        col.Item().Text($"Điện thoại: {contract.StudentPhone}");
                    }

                    col.Item().PaddingTop(10).Text("Điều 1. Nội dung thuê").SemiBold();
                    col.Item().Text(
                        $"Bên A đồng ý cho Bên B thuê giường tại phòng {contract.RoomNumber}, " +
                        $"tầng {contract.RoomFloor}, {contract.AreaName} " +
                        (string.IsNullOrWhiteSpace(contract.RoomTypeName) ? "" : $"({contract.RoomTypeName}) ") +
                        $"trong thời hạn từ ngày {contract.StartDate.ToString("dd/MM/yyyy", Vi)} " +
                        $"đến ngày {contract.EndDate.ToString("dd/MM/yyyy", Vi)}.");

                    col.Item().Text("Điều 2. Giá thuê và thanh toán").SemiBold();
                    col.Item().Text(
                        $"- Tiền thuê phòng: {contract.MonthlyRent.ToString("N0", Vi)} VNĐ/tháng.");
                    col.Item().Text(
                        $"- Tiền đặt cọc: {contract.DepositAmount.ToString("N0", Vi)} VNĐ (hoàn trả khi chấm dứt hợp đồng " +
                        "nếu không vi phạm nội quy và còn đủ người, đủ tài sản).");
                    col.Item().Text(
                        "- Bên B phải thanh toán tiền đặt cọc và tiền thuê tháng đầu theo hóa đơn do Ban quản lý phát hành; " +
                        "các tháng tiếp theo thanh toán trước ngày 10 hàng tháng.");

                    col.Item().Text("Điều 3. Quyền và nghĩa vụ của Bên B").SemiBold();
                    col.Item().Text("- Sử dụng phòng đúng mục đích, giữ gìn tài sản, vệ sinh và an ninh khu vực.");
                    col.Item().Text("- Không tự ý sửa chữa, cải tạo phòng hoặc chuyển nhượng hợp đồng.");
                    col.Item().Text("- Chấp hành nội quy ký túc xá và các quy định của Nhà trường.");

                    col.Item().Text("Điều 4. Chấm dứt và gia hạn hợp đồng").SemiBold();
                    col.Item().Text(
                        "- Hợp đồng chấm dứt khi hết hạn, khi Bên B vi phạm nghiêm trọng nội quy " +
                        "hoặc khi một trong hai bên có thỏa thuận chấm dứt trước thời hạn.");
                    col.Item().Text(
                        "- Khi có nhu cầu ở tiếp, Bên B làm thủ tục gia hạn hợp đồng trước khi hợp đồng hết hạn.");

                    col.Item().PaddingTop(8).Text(
                        "Hai bên đã đọc, hiểu và đồng ý ký kết hợp đồng này. Hợp đồng được lập thành 02 bản, " +
                        "mỗi bên giữ 01 bản có giá trị pháp lý như nhau.");

                    col.Item().PaddingTop(24).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text("ĐẠI DIỆN BÊN A").SemiBold();
                            c.Item().AlignCenter().Text("(Ký, ghi rõ họ tên)").FontSize(9).FontColor(Colors.Grey.Medium);
                            c.Item().Height(70);
                            if (!string.IsNullOrWhiteSpace(contract.ApprovedByName))
                            {
                                c.Item().AlignCenter().Text(contract.ApprovedByName);
                            }
                        });

                        row.RelativeItem().Column(c =>
                        {
                            c.Item().AlignCenter().Text("ĐẠI DIỆN BÊN B").SemiBold();
                            c.Item().AlignCenter().Text("(Ký, ghi rõ họ tên)").FontSize(9).FontColor(Colors.Grey.Medium);
                            c.Item().Height(70);
                            c.Item().AlignCenter().Text(contract.StudentName);
                        });
                    });
                });

                page.Footer().Column(col =>
                {
                    col.Item().LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten2);
                    col.Item().PaddingTop(4).Row(row =>
                    {
                        row.RelativeItem().Text($"Mã hợp đồng: {contract.ContractCode}")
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
