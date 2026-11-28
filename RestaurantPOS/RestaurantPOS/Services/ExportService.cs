using System.Globalization;
using System.IO;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class ExportService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public (bool Success, string Message) ExportReportToExcel(ReportResult report, string filePath)
    {
        try
        {
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("التقرير");
            ws.RightToLeft = true;

            ws.Cell(1, 1).Value = AppSession.CurrentSettings.RestaurantName;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;

            ws.Cell(2, 1).Value = report.Title;
            ws.Cell(2, 1).Style.Font.Bold = true;

            ws.Cell(3, 1).Value = $"تاريخ التصدير: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss", Inv)}";

            for (int c = 0; c < report.Headers.Count; c++)
            {
                var cell = ws.Cell(5, c + 1);
                cell.Value = report.Headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#5B2C83");
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            for (int r = 0; r < report.Rows.Count; r++)
            {
                var row = report.Rows[r];
                var vals = new[] { row.Col1, row.Col2, row.Col3, row.Col4, row.Col5, row.Col6 };
                for (int c = 0; c < report.Headers.Count && c < vals.Length; c++)
                {
                    ws.Cell(6 + r, c + 1).Value = vals[c];
                }
            }

            var summaryRow = 7 + report.Rows.Count;
            ws.Cell(summaryRow, 1).Value = report.SummaryLine;
            ws.Cell(summaryRow, 1).Style.Font.Bold = true;

            ws.Columns().AdjustToContents();
            workbook.SaveAs(filePath);
            return (true, $"تم تصدير ملف Excel بنجاح:\n{filePath}");
        }
        catch (Exception ex)
        {
            return (false, $"فشل تصدير Excel: {ex.Message}");
        }
    }

    public (bool Success, string Message) ExportReportToPdf(ReportResult report, string filePath)
    {
        try
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Tahoma"));

                    page.Header().Column(col =>
                    {
                        col.Item().AlignRight().Text(AppSession.CurrentSettings.RestaurantName).Bold().FontSize(17).FontColor("#461D6B");
                        col.Item().AlignRight().Text(report.Title).Bold().FontSize(13).FontColor("#5B2C83");
                        col.Item().AlignRight().Text($"تاريخ الإصدار: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss", Inv)}").FontSize(9).FontColor(Colors.Grey.Darken1);
                        col.Item().PaddingTop(4).LineHorizontal(2).LineColor("#F2C94C");
                        col.Item().PaddingBottom(6).LineHorizontal(1).LineColor("#5B2C83");
                    });

                    page.Content().PaddingVertical(10).Table(table =>
                    {
                        var colCount = Math.Max(1, report.Headers.Count);
                        table.ColumnsDefinition(columns =>
                        {
                            for (int i = 0; i < colCount; i++)
                                columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            foreach (var h in report.Headers.AsEnumerable().Reverse())
                            {
                                header.Cell().Background("#5B2C83").Padding(6)
                                    .AlignCenter().Text(h).Bold().FontColor(Colors.White).FontSize(9);
                            }
                        });

                        int rowIdx = 0;
                        foreach (var row in report.Rows)
                        {
                            var bg = rowIdx++ % 2 == 0 ? "#FFFFFF" : "#FAF7FE";
                            var vals = new[] { row.Col1, row.Col2, row.Col3, row.Col4, row.Col5, row.Col6 }
                                .Take(colCount).Reverse();
                            foreach (var v in vals)
                            {
                                table.Cell().Background(bg).BorderBottom(1).BorderColor("#C7B9DC")
                                    .Padding(5).AlignCenter().Text(v ?? string.Empty).FontSize(9);
                            }
                        }
                    });

                    page.Footer().Column(col =>
                    {
                        col.Item().PaddingTop(6).Background("#F3ECF9").Padding(6).AlignRight().Text(report.SummaryLine).Bold().FontSize(10).FontColor("#461D6B");
                        col.Item().PaddingTop(4).AlignCenter().Text(x =>
                        {
                            x.Span($"{AppSession.CurrentSettings.RestaurantName}   |   صفحة ");
                            x.CurrentPageNumber();
                            x.Span(" من ");
                            x.TotalPages();
                        });
                    });
                });
            }).GeneratePdf(filePath);

            return (true, $"تم تصدير ملف PDF بنجاح:\n{filePath}");
        }
        catch (Exception ex)
        {
            return (false, $"فشل تصدير PDF: {ex.Message}");
        }
    }
}
