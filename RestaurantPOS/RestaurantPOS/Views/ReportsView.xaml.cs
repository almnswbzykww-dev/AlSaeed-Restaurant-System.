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

    public ReportsView()
    {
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
        RefreshData();
    }

    public void RefreshData() => RunReport();

    private void ReportsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) RunReport();
    }

    private void RunReportBtn_Click(object sender, RoutedEventArgs e) => RunReport();

    private void RunReport()
    {
        var key = ReportsListBox.SelectedValue?.ToString() ?? "DailySales";
        var from = FromDatePicker.SelectedDate ?? DateTime.Today.AddDays(-30);
        var to = ToDatePicker.SelectedDate ?? DateTime.Today;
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
                Binding = new Binding(bindings[i]),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            });
        }
        ReportGrid.ItemsSource = _currentReport.Rows;

        var chartPoints = _currentReport.Rows
            .Take(7)
            .Select(r =>
            {
                var numericStr = new[] { r.Col6, r.Col5, r.Col3, r.Col2 }
                    .FirstOrDefault(v => decimal.TryParse(v?.Replace(",", ""), NumberStyles.Any, Inv, out _));
                decimal.TryParse(numericStr?.Replace(",", ""), NumberStyles.Any, Inv, out var val);
                return new ChartBarPoint { Label = string.IsNullOrWhiteSpace(r.Col2) ? r.Col1 : r.Col1, Value = Math.Max(0, val) };
            })
            .ToList();

        ReportChart.SetData($"ملخص بياني: {_currentReport.Title}", chartPoints);
    }

    private void ExportExcelBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            FileName = $"{_currentReport.Title}_{DateTime.Now.ToString("yyyyMMdd", Inv)}.xlsx"
        };
        if (dlg.ShowDialog() != true) return;

        var res = _exportService.ExportReportToExcel(_currentReport, dlg.FileName);
        if (res.Success) ToastService.ShowSuccess("تم تصدير ملف Excel بنجاح");
        else ToastService.ShowError(res.Message);
    }

    private void ExportPdfBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"{_currentReport.Title}_{DateTime.Now.ToString("yyyyMMdd", Inv)}.pdf"
        };
        if (dlg.ShowDialog() != true) return;

        var res = _exportService.ExportReportToPdf(_currentReport, dlg.FileName);
        if (res.Success) ToastService.ShowSuccess("تم تصدير ملف PDF بنجاح");
        else ToastService.ShowError(res.Message);
    }

    private void PrintReportBtn_Click(object sender, RoutedEventArgs e)
    {
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"طباعة تقرير: {_currentReport.Title}",
            _currentReport.Title,
            () =>
            {
                var doc = LargeVoucherPrintService.CreateA4BaseDocument();
                var periodText = $"الفترة الزمنية: من {_lastFromDate.ToString("dd/MM/yyyy", Inv)} إلى {_lastToDate.ToString("dd/MM/yyyy", Inv)}";
                LargeVoucherPrintService.AddRestaurantA4Header(doc, _currentReport.Title, $"عدد السجلات: {_currentReport.Rows.Count.ToString(Inv)}", periodText);

                var borderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220));
                var altRowBg = new SolidColorBrush(Color.FromRgb(250, 247, 254));
                var purpleDark = new SolidColorBrush(Color.FromRgb(70, 29, 107));

                var table = new Table { CellSpacing = 0, BorderBrush = borderBrush, BorderThickness = new Thickness(1) };
                for (int i = 0; i < _currentReport.Headers.Count; i++)
                    table.Columns.Add(new TableColumn());

                var headerGroup = new TableRowGroup();
                var hRow = new TableRow { Background = new SolidColorBrush(Color.FromRgb(91, 44, 131)) };
                foreach (var h in _currentReport.Headers)
                    hRow.Cells.Add(new TableCell(new Paragraph(new Run(h)) { Foreground = Brushes.White, FontWeight = FontWeights.Bold, Margin = new Thickness(6, 8, 6, 8), TextAlignment = TextAlignment.Center }));
                headerGroup.Rows.Add(hRow);
                table.RowGroups.Add(headerGroup);

                var bodyGroup = new TableRowGroup();
                for (int rowIdx = 0; rowIdx < _currentReport.Rows.Count; rowIdx++)
                {
                    var r = _currentReport.Rows[rowIdx];
                    var row = new TableRow { Background = rowIdx % 2 == 0 ? Brushes.White : altRowBg };
                    var vals = new[] { r.Col1, r.Col2, r.Col3, r.Col4, r.Col5, r.Col6 };
                    for (int c = 0; c < _currentReport.Headers.Count && c < vals.Length; c++)
                    {
                        row.Cells.Add(new TableCell(new Paragraph(new Run(vals[c])) { Margin = new Thickness(5, 6, 5, 6), TextAlignment = TextAlignment.Center })
                        {
                            BorderBrush = borderBrush,
                            BorderThickness = new Thickness(0, 0, 0.5, 0.6)
                        });
                    }
                    bodyGroup.Rows.Add(row);
                }
                table.RowGroups.Add(bodyGroup);
                doc.Blocks.Add(table);
                doc.Blocks.Add(new Paragraph(new Run(_currentReport.SummaryLine))
                {
                    FontSize = 14,
                    FontWeight = FontWeights.Black,
                    Foreground = purpleDark,
                    TextAlignment = TextAlignment.Center,
                    Background = new SolidColorBrush(Color.FromRgb(243, 236, 249)),
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 14, 0, 0)
                });
                LargeVoucherPrintService.AddRestaurantA4Signatures(doc, "توقيع المعد / المسؤول", "توقيع الإدارة / المدير");
                LargeVoucherPrintService.AddRestaurantA4Footer(doc);
                return doc;
            }));
    }
}
