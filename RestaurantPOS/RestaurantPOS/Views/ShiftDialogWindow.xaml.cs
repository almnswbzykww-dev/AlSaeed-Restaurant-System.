using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class ShiftDialogWindow : Window
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private readonly bool _isOpening;
    private readonly ShiftService _shiftService = new();
    private readonly DispatcherTimer _clockTimer;
    private CashierShift? _liveShift;
    private bool _isInitializing = true;

    public ShiftDialogWindow(bool isOpening)
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        _isOpening = isOpening;

        _clockTimer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateDialogClock();
        Closed += (_, _) => _clockTimer.Stop();

        if (_isOpening)
        {
            HeaderText.Text = "فتح وردية كاشير جديدة";
            ConfirmButton.Content = "فتح الوردية";
            OpenPanel.Visibility = Visibility.Visible;
            ClosePanel.Visibility = Visibility.Collapsed;
            OpenCashierText.Text = $"اسم الكاشير: {AppSession.CurrentCashierName}";
            UpdateDialogClock();
        }
        else
        {
            HeaderText.Text = "إغلاق الوردية الحالية";
            ConfirmButton.Content = "إغلاق الوردية";
            OpenPanel.Visibility = Visibility.Collapsed;
            ClosePanel.Visibility = Visibility.Visible;
            LoadCloseShiftDetails();
        }

        _clockTimer.Start();
    }

    private void UpdateDialogClock()
    {
        var nowStr = AppSession.FormatArabicDateTime12H(DateTime.Now);
        if (_isOpening)
            OpenTimeText.Text = $"وقت وتاريخ فتح الوردية: {nowStr}";
        else
            CloseNowTimeText.Text = nowStr;
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void LoadCloseShiftDetails()
    {
        if (AppSession.ActiveShift == null) return;
        _liveShift = _shiftService.ComputeLiveShiftMetrics(AppSession.ActiveShift.ShiftId);
        if (_liveShift == null) return;

        CloseCashierText.Text = _liveShift.CashierName;
        CloseOpenTimeText.Text = AppSession.FormatArabicDateTime12H(_liveShift.OpenedAt);
        CloseNowTimeText.Text = AppSession.FormatArabicDateTime12H(DateTime.Now);
        CloseInvoicesText.Text = _liveShift.TotalInvoices.ToString(Inv);
        CloseTotalSalesText.Text = _liveShift.TotalSales.ToString("N2", Inv);
        CloseBreakdownText.Text = string.Format(Inv, "{0:N0} / {1:N0} / {2:N0}", _liveShift.CashSales, _liveShift.TransferSales, _liveShift.BankSales);
        CloseExpensesText.Text = _liveShift.TotalExpenses.ToString("N2", Inv);
        CloseExpectedText.Text = _liveShift.ExpectedBalance.ToString("N2", Inv);
        ActualBalanceBox.Text = _liveShift.ExpectedBalance.ToString("0.00", Inv);
        UpdateDiff();
    }

    private void ActualBalanceBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) UpdateDiff();
    }

    private void UpdateDiff()
    {
        if (_isInitializing || _liveShift == null || ActualBalanceBox == null || DiffText == null) return;
        var clean = MediaHelper.NormalizeDigits(ActualBalanceBox.Text).Replace(",", ".").Trim();
        if (decimal.TryParse(clean, NumberStyles.Number, Inv, out var actual))
        {
            var diff = actual - _liveShift.ExpectedBalance;
            DiffText.Text = string.Format(Inv, "الفرق: {0:N2}", diff);
            DiffText.Foreground = diff == 0
                ? (TryFindResource("SuccessBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(27, 122, 67)))
                : (TryFindResource("DangerBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(198, 40, 56)));
        }
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isOpening)
        {
            var clean = MediaHelper.NormalizeDigits(OpeningBalanceBox.Text).Replace(",", ".").Trim();
            if (!decimal.TryParse(clean, NumberStyles.Number, Inv, out var opening) || opening < 0)
            {
                ToastService.ShowWarning("أدخل رصيدًا افتتاحيًا صحيحًا.");
                return;
            }
            var res = _shiftService.OpenShift(opening, OpenNotesBox.Text);
            if (!res.Success)
            {
                ToastService.ShowWarning(res.Message);
                return;
            }
            ToastService.ShowSuccess(res.Message);
            DialogResult = true;
        }
        else
        {
            if (_liveShift == null) return;
            var clean = MediaHelper.NormalizeDigits(ActualBalanceBox.Text).Replace(",", ".").Trim();
            if (!decimal.TryParse(clean, NumberStyles.Number, Inv, out var actual) || actual < 0)
            {
                ToastService.ShowWarning("أدخل الرصيد الفعلي بشكل صحيح.");
                return;
            }
            if (!ConfirmDialogWindow.Ask(this, "تأكيد إغلاق الوردية",
                $"هل أنت متأكد من إغلاق وردية الكاشير «{_liveShift.CashierName}» الآن ({AppSession.FormatArabicDateTime12H(DateTime.Now)})؟"))
                return;

            var res = _shiftService.CloseShift(_liveShift.ShiftId, actual);
            if (res.Success)
            {
                ToastService.ShowSuccess(res.Message);
                DialogResult = true;
            }
            else
            {
                ToastService.ShowWarning(res.Message);
            }
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
