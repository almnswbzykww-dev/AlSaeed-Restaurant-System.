using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class CustomersView : UserControl, IRefreshableView
{
    private readonly CustomerService _service = new();
    private int _editingId = 0;
    private CustomerSummaryDto? _selectedCustomer;
    private bool _isInitializing = true;
    private bool _isUpdatingDates;

    public CustomersView()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        RefreshData();
    }

    public void RefreshData()
    {
        var list = _service.SearchCustomers(SearchBox.Text);
        CustomersGrid.ItemsSource = list;

        if (_selectedCustomer != null)
        {
            var refreshed = list.FirstOrDefault(c => c.CustomerId == _selectedCustomer.CustomerId);
            if (refreshed != null)
            {
                _selectedCustomer = refreshed;
                LoadCustomerStatement();
            }
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) RefreshData();
    }

    private void CustomersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || CustomersGrid.SelectedItem is not CustomerSummaryDto c) return;
        _selectedCustomer = c;
        _editingId = c.CustomerId;
        FormHeaderText.Text = $"تعديل العميل: {c.Name}";
        NameBox.Text = c.Name;
        PhoneBox.Text = c.Phone;
        AddressBox.Text = c.Address;

        LoadCustomerStatement();
    }

    private void LoadCustomerStatement()
    {
        if (_selectedCustomer == null)
        {
            StatementHeaderText.Text = "كشف حساب العميل — اختر عميلاً من الجدول أعلاه";
            StatementGrid.ItemsSource = null;
            StatementSummaryText.Text = "إجمالي الفواتير: 0  |  المدفوع: 0  |  المديونية المتبقية: 0";
            return;
        }

        var invoices = _service.GetCustomerInvoices(
            _selectedCustomer.CustomerId,
            StmtFromDatePicker.SelectedDate,
            StmtToDatePicker.SelectedDate);

        StatementHeaderText.Text = $"كشف حساب العميل: «{_selectedCustomer.Name}» ({invoices.Count.ToString(CultureInfo.InvariantCulture)} فاتورة)";
        StatementGrid.ItemsSource = invoices;

        var totalSales = invoices.Sum(i => i.NetTotal);
        var totalPaid = invoices.Sum(i => i.PaidAmount);
        var totalDebt = invoices.Sum(i => i.RemainingAmount);
        StatementSummaryText.Text =
            $"إجمالي الفواتير: {MediaHelper.FormatAmount(totalSales)}  |  المدفوع: {MediaHelper.FormatAmount(totalPaid)}  |  المديونية المتبقية: {MediaHelper.FormatAmount(totalDebt)}";
    }

    private void StmtDate_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!_isInitializing && !_isUpdatingDates) LoadCustomerStatement();
    }

    private void ClearStmtFilterBtn_Click(object sender, RoutedEventArgs e)
    {
        _isUpdatingDates = true;
        StmtFromDatePicker.SelectedDate = null;
        StmtToDatePicker.SelectedDate = null;
        _isUpdatingDates = false;
        LoadCustomerStatement();
    }

    private void PrintStatementBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCustomer == null)
        {
            ToastService.ShowInfo("يرجى الضغط على اسم العميل من الجدول لعرض وطباعة كشف حسابه.");
            return;
        }

        var invoices = (StatementGrid.ItemsSource as IEnumerable<Invoice>)?.ToList() ?? new List<Invoice>();
        var cust = _selectedCustomer;
        var from = StmtFromDatePicker.SelectedDate;
        var to = StmtToDatePicker.SelectedDate;

        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"كشف حساب العميل — {cust.Name}",
            $"كشف حساب {cust.Name}",
            () => LargeVoucherPrintService.BuildCustomerStatementA4Document(cust, invoices, from, to)));
    }

    private void NewBtn_Click(object sender, RoutedEventArgs e)
    {
        _editingId = 0;
        _selectedCustomer = null;
        CustomersGrid.SelectedItem = null;
        FormHeaderText.Text = "إضافة عميل جديد";
        NameBox.Clear();
        PhoneBox.Clear();
        AddressBox.Clear();
        LoadCustomerStatement();
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var res = _service.SaveCustomer(new Customer
        {
            CustomerId = _editingId,
            Name = NameBox.Text,
            Phone = PhoneBox.Text,
            Address = AddressBox.Text
        });
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            NewBtn_Click(sender, e);
            RefreshData();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }
}
