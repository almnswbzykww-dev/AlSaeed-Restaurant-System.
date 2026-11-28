using System.Windows;
using System.Windows.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class InvoicesView : UserControl, IRefreshableView
{
    private readonly PosService _posService = new();
    private readonly ThermalReceiptService _receiptService = new();

    public InvoicesView()
    {
        InitializeComponent();
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-7);
        ToDatePicker.SelectedDate = DateTime.Today;
        RefreshData();
    }

    private bool _suppressDateRefresh;

    public void RefreshData()
    {
        var list = _posService.SearchInvoices(SearchBox.Text, FromDatePicker.SelectedDate, ToDatePicker.SelectedDate);
        InvoicesGrid.ItemsSource = list;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        CountSummaryText.Text = $"إجمالي الفواتير: {list.Count.ToString(inv)}";
        AmountSummaryText.Text = $"إجمالي المبيعات: {MediaHelper.FormatAmount(list.Sum(i => i.NetTotal))}";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshData();
    private void SearchBtn_Click(object sender, RoutedEventArgs e) => RefreshData();
    private void FilterDate_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_suppressDateRefresh && IsLoaded) RefreshData();
    }

    private void ShowAllBtn_Click(object sender, RoutedEventArgs e)
    {
        _suppressDateRefresh = true;
        SearchBox.Clear();
        FromDatePicker.SelectedDate = null;
        ToDatePicker.SelectedDate = null;
        _suppressDateRefresh = false;
        RefreshData();
    }

    private void InvoicesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => ShowSelectedDetails();

    private void ViewDetailsBtn_Click(object sender, RoutedEventArgs e)
    {
        if (InvoicesGrid.SelectedItem is not Invoice)
        {
            ToastService.ShowWarning("يرجى اختيار فاتورة من الجدول أولاً.");
            return;
        }
        ShowSelectedDetails();
    }

    private void ShowSelectedDetails()
    {
        if (InvoicesGrid.SelectedItem is not Invoice inv)
        {
            DetailsGrid.ItemsSource = null;
            DetailsHeaderText.Text = "تفاصيل الفاتورة المحددة";
            DetailsFooterText.Text = "اختر فاتورة لعرض أصنافها";
            return;
        }

        var full = _posService.GetInvoiceById(inv.InvoiceId) ?? inv;
        var orderTypeLabel = string.IsNullOrWhiteSpace(full.OrderType) ? "محلي" : full.OrderType;
        DetailsHeaderText.Text = $"فاتورة رقم: {full.InvoiceNumber} ({orderTypeLabel})";
        DetailsGrid.ItemsSource = full.Items;
        DetailsFooterText.Text = $"الصافي: {full.NetTotal:N2} | المدفوع: {full.PaidAmount:N2} | الباقي: {full.ChangeAmount:N2}";
    }

    private void PrintBtn_Click(object sender, RoutedEventArgs e) => PrintSelected(silent: false);
    private void ReprintBtn_Click(object sender, RoutedEventArgs e) => PrintSelected(silent: false);

    private void PrintSelected(bool silent)
    {
        if (InvoicesGrid.SelectedItem is not Invoice inv)
        {
            ToastService.ShowWarning("اختر فاتورة لطباعتها.");
            return;
        }

        if (silent)
        {
            _receiptService.PrintInvoice(inv.InvoiceId, interactiveFallback: true);
        }
        else
        {
            var full = _posService.GetInvoiceById(inv.InvoiceId);
            if (full != null)
                _receiptService.PrintOrPreview(full, silentIfPrinterConfigured: false);
        }
    }
}
