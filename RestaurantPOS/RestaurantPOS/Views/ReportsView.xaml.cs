using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Win32;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class ReportsView : UserControl, IRefreshableView
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private readonly ReportService _reportService = new();
    private readonly ExportService _exportService = new();
    private ReportResult _currentReport = new();
    private DateTime _lastFromDate = DateTime.Today.AddDays(-30);
    private DateTime _lastToDate = DateTime.Today;
    private bool _isInitializing = true;

    public ReportsView()
    {
        _isInitializing = true;
        InitializeComponent();
        ReportsListBox.ItemsSource = new List<KeyValuePair<string, string>>
        {
            new("DailySales", "تقرير المبيعات اليومية"),
            new("MonthlySales", "تقرير المبيعات الشهرية"),
            new("CashierSales", "تقرير مبيعات الكاشير"),
            new("TopProducts", "الأصناف الأكثر مبيعًا"),
            new("Expenses", "تقرير المصروفات"),
            new("Profits", "تقرير الأرباح"),
            new("PaymentMethods", "تقرير طرق الدفع"),
            new("Inventory", "تقرير المخزون"),
            new("Invoices", "تقرير الفواتير")
        };
        ReportsListBox.SelectedIndex = 0;

        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-30);
        ToDatePicker.SelectedDate = DateTime.Today;
        _isInitializing = false;
        RefreshData();
    }

    public void RefreshData() => RunReport();

    private void ReportsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitializing && IsLoaded) RunReport();
    }

    private void RunReportBtn_Click(object sender, RoutedEventArgs e) => RunReport();

    private void RunReport()
    {
        if (_isInitializing) return;

        try
        {
            var key = ReportsListBox.SelectedValue?.ToString() ?? "DailySales";
            var from = (FromDatePicker.SelectedDate ?? DateTime.Today.AddDays(-30)).Date;
            var to = (ToDatePicker.SelectedDate ?? DateTime.Today).Date;
            if (from > to)
                (from, to) = (to, from);
            _lastFromDate = from;
            _lastToDate = to;

            _currentReport = _reportService.BuildReport(key, from, to);
            ReportTitleText.Text = _currentReport.Title;
            SummaryText.Text = _currentReport.SummaryLine;

            ReportGrid.Columns.Clear();
            var bindings = new[] { "Col1", "Col2", "Col3", "Col4", "Col5", "Col6" };
            for (int i = 0; i < _currentReport.Headers.Count && i < bindings.Length; i++)
            {
                ReportGrid.Columns.Add(new DataGridTextColumn
                {
                    Header = _currentReport.Headers[i],
                    Binding = new Binding(bindings[i]) { Mode = BindingMode.OneWay },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
            }
            ReportGrid.ItemsSource = _currentReport.Rows;

            var chartPoints = BuildChartPoints(key, _currentReport);
            ReportChart.SetData($"ملخص بياني: {_currentReport.Title}", chartPoints);
        }
        catch (Exception ex)
        {
            AppLogger.LogError("ReportsView.RunReport", ex);
            ToastService.ShowError($"تعذر تحميل التقرير: {ex.Message}");
        }
    }

    private static decimal ParseChartValue(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        var clean = raw.Replace(",", "").Replace("%", "").Trim();
        return decimal.TryParse(clean, NumberStyles.Any, Inv, out var val)
            ? Math.Max(0m, val)
            : 0m;
    }

    private static List<ChartBarPoint> BuildChartPoints(string reportKey, ReportResult report)
    {
        if (report.Rows == null || report.Rows.Count == 0)
            return new List<ChartBarPoint>();

        return reportKey switch
        {
            "DailySales" or "MonthlySales" => report.Rows
                .Take(7)
                .Reverse()
                .Select(r => new ChartBarPoint { Label = r.Col1, Value = ParseChartValue(r.Col6) })
                .ToList(),

            "CashierSales" => report.Rows
                .Take(7)
                .Select(r => new ChartBarPoint { Label = r.Col1, Value = ParseChartValue(r.Col6) })
                .ToList(),

            "TopProducts" => report.Rows
                .Take(7)
                .Select(r => new ChartBarPoint
                {
                    Label = string.IsNullOrWhiteSpace(r.Col2) ? r.Col1 : r.Col2,
                    Value = ParseChartValue(r.Col6)
                })
                .ToList(),

            "Expenses" => report.Rows
                .GroupBy(r => string.IsNullOrWhiteSpace(r.Col2) ? "أخرى" : r.Col2)
                .Select(g => new ChartBarPoint
                {
                    Label = g.Key,
                    Value = g.Sum(r => ParseChartValue(r.Col5))
                })
                .OrderByDescending(p => p.Value)
                .Take(7)
                .ToList(),

            "Profits" => report.Rows
                .Take(7)
                .Select(r => new ChartBarPoint
                {
                    Label = r.Col1 switch
                    {
                        "إجمالي صافي المبيعات" => "المبيعات",
                        "إجمالي المصروفات التشغيلية" => "المصروفات",
                        "إجمالي المشتريات" => "المشتريات",
                        "صافي الدخل (المبيعات - المصروفات)" => "صافي الدخل",
                        "صافي التدفق بعد المشتريات" => "الصافي النهائي",
                        _ => r.Col1
                    },
                    Value = ParseChartValue(r.Col5)
                })
                .ToList(),

            "PaymentMethods" => report.Rows
                .Take(7)
                .Select(r => new ChartBarPoint { Label = r.Col1, Value = ParseChartValue(r.Col3) })
                .ToList(),

            "Inventory" => report.Rows
                .Take(7)
                .Select(r => new ChartBarPoint
                {
                    Label = string.IsNullOrWhiteSpace(r.Col2) ? r.Col1 : r.Col2,
                    Value = ParseChartValue(r.Col5)
                })
                .ToList(),

            "Invoices" => report.Rows
                .Take(7)
                .Select(r => new ChartBarPoint { Label = r.Col1, Value = ParseChartValue(r.Col6) })
                .ToList(),

            _ => report.Rows
                .Take(7)
                .Select(r => new ChartBarPoint { Label = r.Col1, Value = ParseChartValue(r.Col6) })
                .ToList()
        };
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var cleaned = new string((name ?? "Report").Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "Report" : cleaned;
    }

    private void ExportExcelBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_currentReport.Headers.Count == 0) RunReport();
        var dlg = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"{SanitizeFileName(_currentReport.Title)}_{DateTime.Now.ToString("yyyyMMdd", Inv)}.xlsx"
        };
        if (dlg.ShowDialog() != true) return;

        var res = _exportService.ExportReportToExcel(_currentReport, dlg.FileName);
        if (res.Success) ToastService.ShowSuccess("تم تصدير ملف Excel بنجاح");
        else ToastService.ShowError(res.Message);
    }

    private void ExportPdfBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_currentReport.Headers.Count == 0) RunReport();
        var dlg = new SaveFileDialog
        {
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"{SanitizeFileName(_currentReport.Title)}_{DateTime.Now.ToString("yyyyMMdd", Inv)}.pdf"
        };
        if (dlg.ShowDialog() != true) return;

        var res = _exportService.ExportReportToPdf(_currentReport, dlg.FileName);
        if (res.Success) ToastService.ShowSuccess("تم تصدير ملف PDF بنجاح");
        else ToastService.ShowError(res.Message);
    }

    private void PrintReportBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_currentReport.Headers.Count == 0) RunReport();
        var periodText = $"من {_lastFromDate.ToString("yyyy/MM/dd", Inv)} إلى {_lastToDate.ToString("yyyy/MM/dd", Inv)}";
        var rowCells = _currentReport.Rows.Select(r =>
        {
            var vals = new[] { r.Col1, r.Col2, r.Col3, r.Col4, r.Col5, r.Col6 };
            return vals.Take(_currentReport.Headers.Count).ToList();
        }).ToList();

        var req = DocumentTemplateService.CreateGeneralReportRequest(
            _currentReport.Title,
            _currentReport.Headers.ToList(),
            rowCells,
            _currentReport.SummaryLine,
            periodText,
            $"RPT-{DateTime.Now:yyyyMMddHHmm}");

        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"طباعة تقرير: {_currentReport.Title}",
            _currentReport.Title,
            () => DocumentTemplateService.BuildA4Document(req)));
    }
}
