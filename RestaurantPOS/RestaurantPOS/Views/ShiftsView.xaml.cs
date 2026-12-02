using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class ShiftsView : UserControl, IRefreshableView
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private readonly ShiftService _shiftService = new();
    private readonly DispatcherTimer _clockTimer;
    private CashierShift? _currentLiveShift;

    public ShiftsView()
    {
        InitializeComponent();
        _clockTimer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateLiveClock();

        RefreshData();
        Loaded += (_, _) =>
        {
            AppSession.ShiftChanged -= RefreshData;
            AppSession.ShiftChanged += RefreshData;
            RefreshData();
            _clockTimer.Start();
        };
        Unloaded += (_, _) =>
        {
            _clockTimer.Stop();
            AppSession.ShiftChanged -= RefreshData;
        };
    }

    private void UpdateLiveClock()
    {
        var now = DateTime.Now;
        LiveShiftDateTimeText.Text = AppSession.FormatArabicDateTime12H(now);

        if (_currentLiveShift != null && _currentLiveShift.Status == ShiftStatus.Open)
        {
            var elapsed = now - _currentLiveShift.OpenedAt;
            if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
            var totalHours = (int)elapsed.TotalHours;
            var durationStr = string.Format(Inv, "{0:D2}:{1:D2}:{2:D2}", totalHours, elapsed.Minutes, elapsed.Seconds);
            ShiftBadgeText.Text = $"وردية مفتوحة حاليًا • المدة: {durationStr}";
        }
    }

    public void RefreshData()
    {
        int? filterUser = AppSession.IsAdmin ? null : AppSession.CurrentUser?.UserId;
        ShiftsGrid.ItemsSource = _shiftService.GetShifts(filterUser);

        if (AppSession.ActiveShift != null)
        {
            var live = _shiftService.ComputeLiveShiftMetrics(AppSession.ActiveShift.ShiftId);
            _currentLiveShift = live ?? AppSession.ActiveShift;
            ShiftActionBtn.Content = "إغلاق الوردية";
            if (live != null)
            {
                CurCashierText.Text = live.CashierName;
                CurStartText.Text = AppSession.FormatArabicDateTime12H(live.OpenedAt);
                CurInvoicesText.Text = live.TotalInvoices.ToString(Inv);
                CurSalesText.Text = live.TotalSales.ToString("N2", Inv);
                CurCashTransferText.Text = string.Format(Inv, "{0:N0} / {1:N0}", live.CashSales, live.TransferSales + live.BankSales);
                CurExpectedText.Text = live.ExpectedBalance.ToString("N2", Inv);
            }
        }
        else
        {
            _currentLiveShift = null;
            ShiftBadgeText.Text = "لا توجد وردية مفتوحة";
            ShiftActionBtn.Content = "فتح وردية جديدة";
            CurCashierText.Text = AppSession.CurrentCashierName;
            CurStartText.Text = "لم تُفتح بعد";
            CurInvoicesText.Text = "0";
            CurSalesText.Text = "0.00";
            CurCashTransferText.Text = "0 / 0";
            CurExpectedText.Text = "0.00";
        }

        UpdateLiveClock();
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
            () => DocumentTemplateService.BuildA4Document(
                DocumentTemplateService.CreateShiftReportRequest(capturedShift))));
    }
}
