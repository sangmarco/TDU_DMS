using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QLKTX.Application.Reporting.Services;

public class ReportExportGenerator
{
    static ReportExportGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFont(@"C:\Windows\Fonts\segoeui.ttf");
        RegisterFont(@"C:\Windows\Fonts\segoeuib.ttf");
    }

    private static string FontFamily => File.Exists(@"C:\Windows\Fonts\segoeui.ttf") ? "Segoe UI" : QuestPDF.Helpers.Fonts.Lato;

    private static void RegisterFont(string path)
    {
        if (File.Exists(path))
        {
            QuestPDF.Drawing.FontManager.RegisterFont(File.OpenRead(path));
        }
    }

    public byte[] GenerateExcel(string title, IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        using var stream = new MemoryStream();

        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook, true))
        {
            var workbookPart = document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();

            var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
            var sheetData = new SheetData();
            worksheetPart.Worksheet = new Worksheet(sheetData);

            var sheets = workbookPart.Workbook.AppendChild(new Sheets());
            sheets.Append(new Sheet
            {
                Id = workbookPart.GetIdOfPart(worksheetPart),
                SheetId = 1,
                Name = "Report"
            });

            sheetData.Append(CreateRow(new[] { title }, bold: true));
            sheetData.Append(CreateRow(headers, bold: true));

            foreach (var row in rows)
            {
                sheetData.Append(CreateRow(row, bold: false));
            }
        }

        return stream.ToArray();
    }

    public byte[] GeneratePdf(string title, string subtitle, IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily(FontFamily).LineHeight(1.3f));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text("BAN QUẢN LÝ KÝ TÚC XÁ").SemiBold().FontSize(11);
                    col.Item().AlignCenter().Text(title).Bold().FontSize(16);
                    if (!string.IsNullOrWhiteSpace(subtitle))
                    {
                        col.Item().AlignCenter().Text(subtitle).FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                    }
                });

                page.Content().PaddingTop(12).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        foreach (var _ in headers)
                        {
                            columns.RelativeColumn();
                        }
                    });

                    table.Header(header =>
                    {
                        foreach (var text in headers)
                        {
                            header.Cell()
                                .Background(QuestPDF.Helpers.Colors.Grey.Lighten3)
                                .BorderBottom(0.5f).BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten1)
                                .Padding(4)
                                .Text(text).SemiBold().FontSize(9);
                        }
                    });

                    foreach (var row in rows)
                    {
                        foreach (var value in row)
                        {
                            table.Cell()
                                .BorderBottom(0.4f).BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten3)
                                .Padding(4)
                                .Text(value).FontSize(9);
                        }
                    }
                });

                page.Footer().AlignRight().Text(text =>
                {
                    text.Span("Trang ").FontSize(8);
                    text.CurrentPageNumber().FontSize(8);
                    text.Span(" / ").FontSize(8);
                    text.TotalPages().FontSize(8);
                });
            });
        }).GeneratePdf();
    }

    private static Row CreateRow(IReadOnlyList<string> values, bool bold)
    {
        var row = new Row();
        foreach (var value in values)
        {
            var cell = new Cell
            {
                DataType = CellValues.String,
                CellValue = new CellValue(value ?? string.Empty)
            };

            row.Append(cell);
        }

        return row;
    }
}
