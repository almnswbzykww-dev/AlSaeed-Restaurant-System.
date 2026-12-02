using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Controls;
using RestaurantPOS.Data;
using RestaurantPOS.Models;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class SalesView : UserControl, IRefreshableView
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private bool _isInitializing = true;

    public SalesView()
    {
        _isInitializing = true;
        InitializeComponent();
        FromDatePicker.SelectedDate = DateTime.Today;
        ToDatePicker.SelectedDate = DateTime.Today;
        _isInitializing = false;
        RefreshData();
    }

    public void RefreshData()
    {
        if (_isInitializing) return;

        var fromDate = (FromDatePicker.SelectedDate ?? DateTime.Today).Date;
        var toDate = (ToDatePicker.SelectedDate ?? DateTime.Today).Date;
        if (fromDate > toDate)
            (fromDate, toDate) = (toDate, fromDate);
        var to = toDate.AddDays(1);
        int? cashierId = AppSession.IsAdmin ? null : AppSession.CurrentUser?.UserId;

        using var db = new AppDbContext();
        var invQ = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= fromDate && i.InvoiceDate < to && i.Status == InvoiceStatus.Completed);
        if (cashierId.HasValue) invQ = invQ.Where(i => i.UserId == cashierId.Value);

        var invoices = invQ.OrderByDescending(i => i.InvoiceDate).ToList();

        var expQ = db.Expenses.AsNoTracking().Where(e => e.ExpenseDate >= fromDate && e.ExpenseDate < to);
        if (cashierId.HasValue) expQ = expQ.Where(e => e.UserId == cashierId.Value);
        var expenses = expQ.Select(e => e.Amount).AsEnumerable().Sum();

        var netSales = invoices.Sum(i => i.NetTotal);
        var cash = invoices.Where(i => i.PaymentMethod == PaymentMethods.Cash).Sum(i => i.NetTotal);
        var transfer = invoices.Where(i => i.PaymentMethod != PaymentMethods.Cash).Sum(i => i.NetTotal);

        TotalSalesText.Text = netSales.ToString("N2", Inv);
        InvoiceCountText.Text = invoices.Count.ToString(Inv);
        CashText.Text = cash.ToString("N2", Inv);
        TransferText.Text = transfer.ToString("N2", Inv);
        ExpensesText.Text = expenses.ToString("N2", Inv);
        NetIncomeText.Text = (netSales - expenses).ToString("N2", Inv);

        SalesGrid.ItemsSource = invoices;

        var chartPoints = invoices
            .GroupBy(i => i.InvoiceDate.Date)
            .OrderBy(g => g.Key)
            .TakeLast(7)
            .Select(g => new ChartBarPoint { Label = g.Key.ToString("dd/MM", Inv), Value = g.Sum(x => x.NetTotal) })
            .ToList();

        if (chartPoints.Count <= 1 && (invoices.Count > 0 || expenses > 0))
        {
            chartPoints = new List<ChartBarPoint>
            {
                new() { Label = "نقدي", Value = cash },
                new() { Label = "تحويل/شبكة", Value = transfer },
                new() { Label = "مصروفات", Value = expenses },
                new() { Label = "الصافي", Value = Math.Max(0m, netSales - expenses) }
            };
        }

        SalesChart.SetData("توزيع مبيعات الفترة", chartPoints);
    }

    private void TodayFilter_Click(object sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = DateTime.Today;
        ToDatePicker.SelectedDate = DateTime.Today;
        RefreshData();
    }

    private void YesterdayFilter_Click(object sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-1);
        ToDatePicker.SelectedDate = DateTime.Today.AddDays(-1);
        RefreshData();
    }

    private void WeekFilter_Click(object sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-6);
        ToDatePicker.SelectedDate = DateTime.Today;
        RefreshData();
    }

    private void MonthFilter_Click(object sender, RoutedEventArgs e)
    {
        FromDatePicker.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        ToDatePicker.SelectedDate = DateTime.Today;
        RefreshData();
    }

    private void CustomFilter_Click(object sender, RoutedEventArgs e) => RefreshData();
}
