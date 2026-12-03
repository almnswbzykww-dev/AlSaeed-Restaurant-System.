using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class InventoryView : UserControl, IRefreshableView
{
    private readonly InventoryAndPurchaseService _service = new();
    private bool _isInitializing = true;

    public InventoryView()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        AdjustBtn.IsEnabled = AppSession.IsAdmin;
        AddInventoryBtn.IsEnabled = AppSession.IsAdmin;
        DeleteInventoryBtn.IsEnabled = AppSession.IsAdmin;
        RefreshData();
    }

    public void RefreshData() => LoadData();

    private void LoadData()
    {
        if (_isInitializing) return;
        var all = _service.GetProducts(includeInactive: false);
        int lowCount = all.Count(p => p.IsLowStock);
        if (lowCount > 0)
        {
            LowStockBanner.Text = $"تنبيه: كمية {lowCount} أصناف وصلت إلى حد التنبيه أو أقل!";
            LowStockBanner.Foreground = TryFindResource("DangerBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(198, 40, 56));
            LowStockAlertBox.Background = new SolidColorBrush(Color.FromRgb(253, 236, 236));
        }
        else
        {
            LowStockBanner.Text = "جميع الأصناف ضمن الحد الآمن للمخزون";
            LowStockBanner.Foreground = TryFindResource("SuccessBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(27, 122, 67));
            LowStockAlertBox.Background = new SolidColorBrush(Color.FromRgb(234, 247, 239));
        }

        StockGrid.ItemsSource = OnlyLowCheck.IsChecked == true
            ? all.Where(p => p.IsLowStock).ToList()
            : all;

        TransactionsGrid.ItemsSource = _service.GetInventoryTransactions();
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (!_isInitializing) LoadData();
    }
    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => LoadData();

    private void AddInventoryBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdmin)
        {
            ToastService.ShowWarning("إضافة المخزون متاحة لمدير النظام فقط.");
            return;
        }
        var cats = _service.GetCategories().Select(c => c.Name).ToList();
        NewStockCategoryCombo.ItemsSource = cats;
        NewStockCategoryCombo.Text = cats.FirstOrDefault() ?? "عام";
        NewStockNameBox.Clear();
        NewStockUnitBox.Text = "قطعة";
        NewStockQtyBox.Text = "0";
        NewStockReorderBox.Text = "5";
        NewStockPriceBox.Text = "0";
        AddInventoryOverlay.Visibility = Visibility.Visible;
        NewStockNameBox.Focus();
    }

    private void CancelAddInventoryBtn_Click(object sender, RoutedEventArgs e)
    {
        AddInventoryOverlay.Visibility = Visibility.Collapsed;
    }

    private void SaveNewInventoryBtn_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NewStockNameBox.Text))
        {
            ToastService.ShowWarning("يرجى إدخال اسم الصنف.");
            NewStockNameBox.Focus();
            return;
        }
        if (!MediaHelper.TryParseDecimal(NewStockQtyBox.Text, out var qty) || qty < 0)
        {
            ToastService.ShowWarning("أدخل كمية صحيحة (0 أو أكبر).");
            return;
        }
        if (!MediaHelper.TryParseDecimal(NewStockReorderBox.Text, out var reorder) || reorder < 0)
            reorder = 5m;
        if (!MediaHelper.TryParseDecimal(NewStockPriceBox.Text, out var price) || price < 0)
            price = 0m;

        var res = _service.AddInventoryItem(
            NewStockNameBox.Text,
            NewStockCategoryCombo.Text,
            qty,
            NewStockUnitBox.Text,
            reorder,
            price);

        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            AddInventoryOverlay.Visibility = Visibility.Collapsed;
            LoadData();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void DeleteInventoryBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdmin)
        {
            ToastService.ShowWarning("حذف المخزون متاح لمدير النظام فقط.");
            return;
        }
        if (StockGrid.SelectedItem is not Product p)
        {
            ToastService.ShowInfo("اختر صنفًا من جدول المخزون لحذفه.");
            return;
        }

        if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), "حذف المخزون", $"هل تريد حذف الصنف «{p.Name}» من المخزون؟"))
            return;

        var res = _service.DeleteInventoryItem(p.ProductId);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            LoadData();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void AdjustBtn_Click(object sender, RoutedEventArgs e)
    {
        if (StockGrid.SelectedItem is not Product p)
        {
            ToastService.ShowInfo("اختر صنفًا من جدول المخزون أولاً.");
            return;
        }

        var prompt = new InputPromptWindow($"تحديث كمية: {p.Name}", "أدخل الكمية الفعلية الجديدة:", p.CurrentStock.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))
        {
            Owner = Window.GetWindow(this)
        };
        if (prompt.ShowDialog() != true) return;

        if (!MediaHelper.TryParseDecimal(prompt.InputText, out var qty) || qty < 0)
        {
            ToastService.ShowWarning("أدخل كمية صحيحة.");
            return;
        }

        var res = _service.AdjustStock(p.ProductId, qty, "تعديل جرد يدوي");
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            LoadData();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }
}
