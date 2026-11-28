using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class ExpenseCategoryWindow : Window
{
    private sealed class MonthSummaryItem
    {
        public string MonthKey { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Total { get; set; }
    }

    private readonly InventoryAndPurchaseService _service = new();
    private readonly string _category;
    private List<Expense> _allCategoryExpenses = new();

    private bool _isInitializing = true;

    public ExpenseCategoryWindow(string category)
    {
        InitializeComponent();
        _category = string.IsNullOrWhiteSpace(category) ? "أخرى" : category.Trim();
        TitleText.Text = $"صفحة مصروفات «{_category}»";
        EntriesHeaderText.Text = $"كشف وسجلات «{_category}»";

        FromDatePicker.SelectedDate = DateTime.Today.AddDays(-30);
        ToDatePicker.SelectedDate = DateTime.Today;
        _isInitializing = false;

        LoadCategoryData();
    }

    private void LoadCategoryData()
    {
        _allCategoryExpenses = _service.GetExpensesByCategory(_category);

        var months = _allCategoryExpenses
            .GroupBy(e => e.ExpenseDate.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .OrderByDescending(g => g.Key)
            .Select(g => new MonthSummaryItem
            {
                MonthKey = g.Key,
                Count = g.Count(),
                Total = g.Sum(x => x.Amount)
            })
            .ToList();

        MonthsSummaryGrid.ItemsSource = months;
        ApplyDateFilter();
    }

    private void ApplyDateFilter()
    {
        if (_isInitializing) return;

        var from = FromDatePicker.SelectedDate?.Date;
        var to = ToDatePicker.SelectedDate?.Date;

        var filtered = _allCategoryExpenses.Where(e =>
        {
            var d = e.ExpenseDate.Date;
            if (from.HasValue && d < from.Value) return false;
            if (to.HasValue && d > to.Value) return false;
            return true;
        }).ToList();

        EntriesGrid.ItemsSource = filtered;
        var inv = CultureInfo.InvariantCulture;
        CategorySummaryText.Text = $"الإجمالي ({filtered.Count.ToString(inv)} سجل): {MediaHelper.FormatAmount(filtered.Sum(e => e.Amount))}";
    }

    private void DateFilter_Changed(object? sender, SelectionChangedEventArgs e) => ApplyDateFilter();

    private void ApplyDateFilterBtn_Click(object sender, RoutedEventArgs e) => ApplyDateFilter();

    private void ClearDateFilterBtn_Click(object sender, RoutedEventArgs e)
    {
        _isInitializing = true;
        FromDatePicker.SelectedDate = null;
        ToDatePicker.SelectedDate = null;
        _isInitializing = false;
        ApplyDateFilter();
    }

    private void MonthsSummaryGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MonthsSummaryGrid.SelectedItem is MonthSummaryItem item &&
            DateTime.TryParseExact(item.MonthKey + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var monthStart))
        {
            _isInitializing = true;
            FromDatePicker.SelectedDate = monthStart;
            ToDatePicker.SelectedDate = monthStart.AddMonths(1).AddDays(-1);
            _isInitializing = false;
            ApplyDateFilter();
        }
    }

    private void PrintCategoryBtn_Click(object sender, RoutedEventArgs e)
    {
        var visibleList = (EntriesGrid.ItemsSource as IEnumerable<Expense>)?.ToList() ?? _allCategoryExpenses;
        if (visibleList.Count == 0)
        {
            ToastService.ShowInfo($"لا توجد سجلات مسجلة لبند «{_category}» ضمن التاريخ المحدد.");
            return;
        }

        var from = FromDatePicker.SelectedDate;
        var to = ToDatePicker.SelectedDate;
        WindowGuard.ShowSingleModal(this, () => new LargeDocumentPreviewWindow(
            $"طباعة سند «{_category}»",
            $"كشف مصروفات {_category}",
            () => LargeVoucherPrintService.BuildExpenseCategoryA4Document(_category, visibleList, from, to)));
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
