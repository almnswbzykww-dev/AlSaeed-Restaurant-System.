using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class ShiftsView : UserControl, IRefreshableView
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private readonly ShiftService _shiftService = new();

    public ShiftsView()
    {
        InitializeComponent();
        RefreshData();
        AppSession.ShiftChanged += RefreshData;
        Unloaded += (_, _) => AppSession.ShiftChanged -= RefreshData;
    }

    public void RefreshData()
    {
        int? filterUser = AppSession.IsAdmin ? null : AppSession.CurrentUser?.UserId;
        ShiftsGrid.ItemsSource = _shiftService.GetShifts(filterUser);

        if (AppSession.ActiveShift != null)
        {
            var live = _shiftService.ComputeLiveShiftMetrics(AppSession.ActiveShift.ShiftId);
            ShiftBadgeText.Text = "وردية مفتوحة حاليًا";
            ShiftActionBtn.Content = "إغلاق الوردية";
            if (live != null)
            {
                CurCashierText.Text = live.CashierName;
                CurStartText.Text = live.OpenedAt.ToString("dd/MM/yyyy HH:mm", Inv);
                CurInvoicesText.Text = live.TotalInvoices.ToString(Inv);
                CurSalesText.Text = live.TotalSales.ToString("N2", Inv);
                CurCashTransferText.Text = string.Format(Inv, "{0:N0} / {1:N0}", live.CashSales, live.TransferSales + live.BankSales);
                CurExpectedText.Text = live.ExpectedBalance.ToString("N2", Inv);
            }
        }
        else
        {
            ShiftBadgeText.Text = "لا توجد وردية مفتوحة";
            ShiftActionBtn.Content = "فتح وردية جديدة";
            CurCashierText.Text = AppSession.CurrentCashierName;
            CurStartText.Text = "-";
            CurInvoicesText.Text = "0";
            CurSalesText.Text = "0.00";
            CurCashTransferText.Text = "0 / 0";
            CurExpectedText.Text = "0.00";
        }
    }

    private void ShiftActionBtn_Click(object sender, RoutedEventArgs e)
    {
        bool isOpening = AppSession.ActiveShift == null;
        if (WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new ShiftDialogWindow(isOpening)) == true)
            RefreshData();
    }

    private void PrintShiftReportBtn_Click(object sender, RoutedEventArgs e)
    {
        var shift = ShiftsGrid.SelectedItem as CashierShift ?? AppSession.ActiveShift;
        if (shift == null)
        {
            ToastService.ShowWarning("اختر وردية من الجدول لطباعة تقريرها.");
            return;
        }

        if (shift.Status == ShiftStatus.Open)
        {
            shift = _shiftService.ComputeLiveShiftMetrics(shift.ShiftId) ?? shift;
        }

        var capturedShift = shift;
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"تقرير وردية {capturedShift.CashierName}",
            $"تقرير وردية {capturedShift.CashierName}",
            () =>
            {
                var doc = LargeVoucherPrintService.CreateA4BaseDocument();
                var closedLabel = capturedShift.ClosedAt.HasValue
                    ? capturedShift.ClosedAt.Value.ToString("dd/MM/yyyy HH:mm:ss", Inv)
                    : "مفتوحة حاليًا";
                var periodStr = $"الفترة الزمنية: من {capturedShift.OpenedAt.ToString("dd/MM/yyyy HH:mm", Inv)} إلى {closedLabel}";
                LargeVoucherPrintService.AddRestaurantA4Header(doc, "تقرير وردية الكاشير", $"رقم الوردية: #{capturedShift.ShiftId.ToString(Inv)}", periodStr);

                var table = new Table { CellSpacing = 0, BorderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220)), BorderThickness = new Thickness(1) };
                table.Columns.Add(new TableColumn { Width = new GridLength(240) });
                table.Columns.Add(new TableColumn { Width = new GridLength(480) });

                void AddRow(string k, string v, bool bold = false)
                {
                    var r = new TableRow();
                    r.Cells.Add(new TableCell(new Paragraph(new Run(k)) { FontWeight = FontWeights.Bold, Margin = new Thickness(8) })
                    {
                        Background = new SolidColorBrush(Color.FromRgb(243, 236, 249)),
                        BorderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220)),
                        BorderThickness = new Thickness(0, 0, 1, 0.8)
                    });
                    r.Cells.Add(new TableCell(new Paragraph(new Run(v)) { FontWeight = bold ? FontWeights.Black : FontWeights.SemiBold, Margin = new Thickness(8) })
                    {
                        BorderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220)),
                        BorderThickness = new Thickness(0, 0, 0, 0.8)
                    });
                    var rg = new TableRowGroup();
                    rg.Rows.Add(r);
                    table.RowGroups.Add(rg);
                }

                AddRow("الكاشير:", capturedShift.CashierName, true);
                AddRow("وقت البداية:", capturedShift.OpenedAt.ToString("dd/MM/yyyy HH:mm:ss", Inv));
                AddRow("وقت الإغلاق:", closedLabel);
                AddRow("الرصيد الافتتاحي:", MediaHelper.FormatAmount(capturedShift.OpeningBalance));
                AddRow("عدد الفواتير:", capturedShift.TotalInvoices.ToString(Inv));
                AddRow("إجمالي المبيعات:", MediaHelper.FormatAmount(capturedShift.TotalSales), true);
                AddRow("النقدي / التحويل / الشبكة:", $"{capturedShift.CashSales.ToString("0.##", Inv)} / {capturedShift.TransferSales.ToString("0.##", Inv)} / {capturedShift.BankSales.ToString("0.##", Inv)}");
                AddRow("المصروفات:", MediaHelper.FormatAmount(capturedShift.TotalExpenses));
                AddRow("الرصيد المتوقع:", MediaHelper.FormatAmount(capturedShift.ExpectedBalance), true);
                AddRow("الرصيد الفعلي / الفرق:", $"{MediaHelper.FormatAmount(capturedShift.ActualBalance)}   |   الفرق: {MediaHelper.FormatAmount(capturedShift.Difference)}", true);

                doc.Blocks.Add(table);
                LargeVoucherPrintService.AddRestaurantA4Signatures(doc, "توقيع الكاشير", "توقيع الإدارة / المراجع");
                LargeVoucherPrintService.AddRestaurantA4Footer(doc);
                return doc;
            }));
    }
}
