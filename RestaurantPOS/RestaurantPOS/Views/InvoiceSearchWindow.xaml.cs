using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class InvoiceSearchWindow : Window
{
    private readonly PosService _posService = new();
    private readonly ThermalReceiptService _receiptService = new();
    public Invoice? SelectedInvoice { get; private set; }

    public InvoiceSearchWindow()
    {
        InitializeComponent();
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-7);
        ToDatePicker.SelectedDate = DateTime.Today;
        LoadData();
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private bool _suppressDateRefresh;

    private void LoadData()
    {
        var list = _posService.SearchInvoices(SearchBox.Text, FromDatePicker.SelectedDate, ToDatePicker.SelectedDate);
        InvoicesGrid.ItemsSource = list;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => LoadData();
    private void SearchButton_Click(object sender, RoutedEventArgs e) => LoadData();

    private void FilterDate_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_suppressDateRefresh && IsLoaded) LoadData();
    }

    private void ShowAllButton_Click(object sender, RoutedEventArgs e)
    {
        _suppressDateRefresh = true;
        SearchBox.Clear();
        FromDatePicker.SelectedDate = null;
        ToDatePicker.SelectedDate = null;
        _suppressDateRefresh = false;
        LoadData();
    }

    private void InvoicesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        bool hasSelection = InvoicesGrid.SelectedItem is Invoice;
        LoadBtn.IsEnabled = hasSelection;
        PrintBtn.IsEnabled = hasSelection;
    }

    private void LoadButton_Click(object sender, RoutedEventArgs e)
    {
        if (InvoicesGrid.SelectedItem is Invoice inv)
        {
            SelectedInvoice = _posService.GetInvoiceById(inv.InvoiceId);
            DialogResult = true;
        }
    }

    private void PrintButton_Click(object sender, RoutedEventArgs e)
    {
        if (InvoicesGrid.SelectedItem is Invoice inv)
        {
            _receiptService.PrintInvoice(inv.InvoiceId, interactiveFallback: true);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
