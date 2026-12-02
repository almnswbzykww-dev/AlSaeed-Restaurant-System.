using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public class InvoiceRowViewModel
{
    public int RowNumber { get; set; }
    public InvoiceItem Item { get; set; } = new();
    public int ProductId => Item.ProductId;
    public string ProductCode => Item.ProductCode;
    public string ProductName => Item.ProductName;
    public Geometry IconGeometry => Item.IconGeometry;
    public Brush IconBrush => Item.IconBrush;
    public Brush IconBgBrush => Item.IconBgBrush;
    public Brush IconBorderBrush => Item.IconBorderBrush;
    public decimal Quantity => Item.Quantity;
    public decimal UnitPrice => Item.UnitPrice;
    public decimal DiscountAmount => Item.DiscountAmount;
    public decimal LineTotal => Item.LineTotal;
}

public partial class CashierPosView : UserControl, IRefreshableView
{
    private readonly PosService _posService = new();
    private readonly InventoryAndPurchaseService _catalogService = new();
    private readonly ThermalReceiptService _receiptService = new();
    private readonly ObservableCollection<InvoiceRowViewModel> _rows = new();

    private Product? _selectedProduct;
    private Product? _pendingMealForOrderType;
    private Invoice? _lastSavedInvoice;
    private Invoice? _mostRecentSavedInvoice;
    private bool _isInitializing = true;
    private bool _isUpdatingTotals;
    private bool _userEditedPaidAmount;
    private string _selectedPaymentMethod = PaymentMethods.Cash;
    private string _selectedOrderType = "محلي";

    public CashierPosView()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        InvoiceItemsGrid.ItemsSource = _rows;
        LoadCatalog();
        StartNewInvoice();

        Loaded += (_, _) =>
        {
            AppSession.SettingsChanged -= OnSettingsChanged;
            AppSession.SettingsChanged += OnSettingsChanged;
            RecalculateTotals();
        };
        Unloaded += (_, _) => AppSession.SettingsChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged() => RecalculateTotals();

    public void RefreshData()
    {
        LoadCatalog();
        RecalculateTotals();
    }

    private MainWindow? HostMainWindow => Window.GetWindow(this) as MainWindow;

    private void LoadCatalog()
    {
        if (_isInitializing || QuickProductsList == null || SearchProductBox == null) return;
        QuickProductsList.ItemsSource = _catalogService.GetProducts(
            includeInactive: false,
            SearchProductBox.Text,
            null);
    }

    private void StartNewInvoice()
    {
        _lastSavedInvoice = null;
        _selectedProduct = null;
        _pendingMealForOrderType = null;
        OrderTypeOverlay.Visibility = Visibility.Collapsed;
        _userEditedPaidAmount = false;
        _rows.Clear();

        SetOrderType("محلي");
        InvoiceNumberBadgeText.Text = $"رقم الفاتورة: {_posService.GenerateNextInvoiceNumber()}";
        if (HostMainWindow != null)
            HostMainWindow.ActiveCustomerName = string.Empty;

        SearchProductBox.Clear();
        SetPaymentMethod(PaymentMethods.Cash);

        _isUpdatingTotals = true;
        InvoiceDiscountBox.Text = "0";
        PaidAmountBox.Text = "0";
        _isUpdatingTotals = false;

        RecalculateTotals();
        SearchProductBox.Focus();
    }

    private void SetOrderType(string orderType)
    {
        _selectedOrderType = string.IsNullOrWhiteSpace(orderType) ? "محلي" : orderType;
        OrderTypeBadgeText.Text = $"نوع الطلب: {_selectedOrderType}";
        if (_selectedOrderType == "سفري")
        {
            OrderTypeBadgeBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F2C94C"));
            OrderTypeBadgeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#241438"));
        }
        else
        {
            OrderTypeBadgeBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E1147"));
            OrderTypeBadgeText.Foreground = Brushes.White;
        }
    }

    private void OrderTypeBadgeBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSavedInvoice != null) return;
        SetOrderType(_selectedOrderType == "محلي" ? "سفري" : "محلي");
    }

    private void SearchProductBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;
        LoadCatalog();
    }

    private void SearchQuickBtn_Click(object sender, RoutedEventArgs e)
    {
        LoadCatalog();
        if (QuickProductsList.Items.Count > 0)
        {
            QuickProductsList.SelectedIndex = 0;
            if (QuickProductsList.SelectedItem is Product p)
            {
                _selectedProduct = p;
                PromptOrderTypeForMeal(p);
            }
        }
    }

    private void SearchProductBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down && QuickProductsList.Items.Count > 0)
        {
            QuickProductsList.SelectedIndex = 0;
            QuickProductsList.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            if (QuickProductsList.SelectedItem is Product selected)
            {
                PromptOrderTypeForMeal(selected);
                e.Handled = true;
            }
            else if (QuickProductsList.Items.Count > 0 && QuickProductsList.Items[0] is Product first)
            {
                PromptOrderTypeForMeal(first);
                e.Handled = true;
            }
        }
    }

    private void QuickProductsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (QuickProductsList.SelectedItem is Product product)
            _selectedProduct = product;
    }

    private void QuickProductItem_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBoxItem item && item.DataContext is Product product)
        {
            _selectedProduct = product;
            QuickProductsList.SelectedItem = product;
            PromptOrderTypeForMeal(product);
            e.Handled = true;
        }
    }

    private void QuickProductsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (QuickProductsList.SelectedItem is Product product)
        {
            _selectedProduct = product;
            PromptOrderTypeForMeal(product);
        }
    }

    private void AddItemButton_Click(object sender, RoutedEventArgs e)
    {
        var target = _selectedProduct ?? (QuickProductsList.SelectedItem as Product);
        if (target == null)
        {
            ToastService.ShowWarning("يرجى اختيار وجبة من قائمة «بحث عن وجبة» أولاً.");
            SearchProductBox.Focus();
            return;
        }
        PromptOrderTypeForMeal(target);
    }

    private void PromptOrderTypeForMeal(Product product)
    {
        if (_lastSavedInvoice != null)
        {
            ToastService.ShowWarning("هذه الفاتورة محفوظة بالفعل. اضغط «فاتورة جديدة» للبدء.");
            return;
        }
        _pendingMealForOrderType = product;
        PendingMealNameText.Text = product.Name;
        PendingMealPriceText.Text = $"السعر: {product.Price.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}";
        PendingMealIconPath.Data = product.IconGeometry;
        PendingMealIconPath.Fill = product.IconBrush;
        PendingMealIconBorder.Background = product.IconBgBrush;
        PendingMealIconBorder.BorderBrush = product.IconBorderBrush;
        OrderTypeOverlay.Visibility = Visibility.Visible;
    }

    private void ChooseTakeawayBtn_Click(object sender, RoutedEventArgs e) => ConfirmOrderTypeAndAdd("سفري");

    private void ChooseDineInBtn_Click(object sender, RoutedEventArgs e) => ConfirmOrderTypeAndAdd("محلي");

    private void CancelOrderTypeBtn_Click(object sender, RoutedEventArgs e)
    {
        _pendingMealForOrderType = null;
        OrderTypeOverlay.Visibility = Visibility.Collapsed;
    }

    private void ConfirmOrderTypeAndAdd(string chosenOrderType)
    {
        var meal = _pendingMealForOrderType;
        _pendingMealForOrderType = null;
        OrderTypeOverlay.Visibility = Visibility.Collapsed;
        if (meal == null) return;

        SetOrderType(chosenOrderType);
        AddProductToInvoice(meal);
    }

    private void AddProductToInvoice(Product product, decimal qty = 1m)
    {
        if (_lastSavedInvoice != null)
        {
            ToastService.ShowWarning("هذه الفاتورة محفوظة بالفعل. اضغط «فاتورة جديدة» للبدء.");
            return;
        }

        var existing = _rows.FirstOrDefault(r => r.ProductId == product.ProductId && r.UnitPrice == product.Price);
        if (existing != null)
        {
            existing.Item.Quantity += qty;
            existing.Item.LineTotal = Math.Max(0m, (existing.Item.UnitPrice * existing.Item.Quantity) - existing.Item.DiscountAmount);
            InvoiceItemsGrid.Items.Refresh();
        }
        else
        {
            var lineTotal = Math.Max(0m, product.Price * qty);
            _rows.Add(new InvoiceRowViewModel
            {
                RowNumber = _rows.Count + 1,
                Item = new InvoiceItem
                {
                    ProductId = product.ProductId,
                    ProductCode = product.Code,
                    ProductName = product.Name,
                    CategoryName = product.CategoryName,
                    IconKey = MealIconHelper.ResolveIconKey(product.Name, product.CategoryName, product.IconKey),
                    Unit = product.Unit,
                    Quantity = qty,
                    UnitPrice = product.Price,
                    DiscountAmount = 0m,
                    LineTotal = lineTotal
                }
            });
        }

        RecalculateTotals();
    }

    private void RenumberRows()
    {
        for (int i = 0; i < _rows.Count; i++)
            _rows[i].RowNumber = i + 1;
        InvoiceItemsGrid.Items.Refresh();
    }

    private void UpdateQtyButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSavedInvoice != null) return;
        if (InvoiceItemsGrid.SelectedItem is not InvoiceRowViewModel row)
        {
            ToastService.ShowWarning("اختر صنفًا من جدول «تفاصيل الفاتورة» لتعديل كميته.");
            return;
        }

        var input = InputPromptWindow.Ask(
            Window.GetWindow(this),
            "تعديل الكمية",
            $"أدخل الكمية الجديدة للوجبة ({row.ProductName}):",
            row.Quantity.ToString("0.##", CultureInfo.InvariantCulture));

        if (string.IsNullOrWhiteSpace(input)) return;
        if (!MediaHelper.TryParseDecimal(input, out var newQty) || newQty <= 0)
        {
            ToastService.ShowWarning("أدخل كمية صحيحة أكبر من صفر.");
            return;
        }

        row.Item.Quantity = newQty;
        row.Item.LineTotal = Math.Max(0m, (row.Item.UnitPrice * row.Item.Quantity) - row.Item.DiscountAmount);
        InvoiceItemsGrid.Items.Refresh();
        RecalculateTotals();
    }

    private void RemoveItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSavedInvoice != null) return;
        if (InvoiceItemsGrid.SelectedItem is not InvoiceRowViewModel row)
        {
            ToastService.ShowWarning("اختر صنفًا من الجدول لحذفه.");
            return;
        }
        _rows.Remove(row);
        RenumberRows();
        RecalculateTotals();
    }

    private void NewInvoiceButton_Click(object sender, RoutedEventArgs e)
    {
        if (_rows.Count > 0 && _lastSavedInvoice == null)
        {
            if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), "فاتورة جديدة", "هل تريد مسح الفاتورة الحالية وبدء فاتورة جديدة؟"))
                return;
        }
        StartNewInvoice();
    }

    private void PaymentTile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string method)
        {
            SetPaymentMethod(method);
            _userEditedPaidAmount = false;
            if (method == PaymentMethods.Credit)
            {
                var custName = HostMainWindow?.ActiveCustomerName?.Trim();
                if (string.IsNullOrWhiteSpace(custName) || custName == "زبون نقدي")
                {
                    ToastService.ShowInfo("تم اختيار الدفع آجل — اكتب اسم العميل في الأعلى ليُضاف لحسابه تلقائيًا.");
                    HostMainWindow?.FocusCustomerBox();
                }
                else
                {
                    ToastService.ShowSuccess($"سيتم ترحيل الفاتورة آجلاً على حساب العميل: «{custName}»");
                }
            }
            RecalculateTotals();
        }
    }

    private void SetPaymentMethod(string method)
    {
        _selectedPaymentMethod = method;
        var primary = TryFindResource("PrimaryButtonStyle") as Style;
        var secondary = TryFindResource("SecondaryButtonStyle") as Style;

        bool isBank = method == PaymentMethods.Card || method == PaymentMethods.Bank;

        if (primary != null && secondary != null)
        {
            PayCashBtn.Style = method == PaymentMethods.Cash ? primary : secondary;
            PayTransferBtn.Style = method == PaymentMethods.Transfer ? primary : secondary;
            PayBankBtn.Style = isBank ? primary : secondary;
            PayCreditBtn.Style = method == PaymentMethods.Credit ? primary : secondary;
        }

        UpdateTileColors(PayCashBtn, method == PaymentMethods.Cash);
        UpdateTileColors(PayTransferBtn, method == PaymentMethods.Transfer);
        UpdateTileColors(PayBankBtn, isBank);
        UpdateTileColors(PayCreditBtn, method == PaymentMethods.Credit);
    }

    private void UpdateTileColors(Button btn, bool active)
    {
        if (btn.Content is StackPanel sp)
        {
            var fg = active ? Brushes.White : (TryFindResource("PurpleDarkBrush") as Brush ?? Brushes.Purple);
            var txtFg = active ? Brushes.White : (TryFindResource("TextDarkBrush") as Brush ?? Brushes.Black);
            foreach (var child in sp.Children)
            {
                if (child is System.Windows.Shapes.Path p) p.Fill = fg;
                if (child is TextBlock tb) tb.Foreground = txtFg;
            }
        }
    }

    private void TotalsInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing && !_isUpdatingTotals) RecalculateTotals();
    }

    private void PaidAmountBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing || _isUpdatingTotals) return;
        _userEditedPaidAmount = true;
        RecalculateTotals();
    }

    private void RecalculateTotals()
    {
        if (_isInitializing || InvoiceDiscountBox == null || PaidAmountBox == null ||
            SubTotalText == null || TaxLabelText == null || TaxText == null || NetTotalText == null ||
            ChangeLabelText == null || RemainingOrChangeText == null || ChangeBoxBorder == null)
        {
            return;
        }

        var settings = AppSession.CurrentSettings;
        var subTotal = _rows.Sum(r => r.LineTotal);

        MediaHelper.TryParseDecimal(InvoiceDiscountBox.Text, out var discount);
        if (discount < 0) discount = 0;

        decimal taxableBase = Math.Max(0m, subTotal - discount);
        decimal taxRate = settings.TaxEnabled ? settings.DefaultTaxRate : 0m;
        decimal tax = settings.TaxEnabled ? Math.Round(taxableBase * (taxRate / 100m), 2) : 0m;
        decimal deliveryFee = settings.DeliveryFeeEnabled ? settings.DefaultDeliveryFee : 0m;
        decimal netTotal = Math.Max(0m, taxableBase + tax + deliveryFee);

        if (!_userEditedPaidAmount)
        {
            _isUpdatingTotals = true;
            PaidAmountBox.Text = _selectedPaymentMethod == PaymentMethods.Credit
                ? "0"
                : netTotal.ToString("0.##", CultureInfo.InvariantCulture);
            _isUpdatingTotals = false;
        }

        MediaHelper.TryParseDecimal(PaidAmountBox.Text, out var paid);
        if (paid < 0) paid = 0;

        TaxLabelText.Text = settings.TaxEnabled ? $"الضريبة ({taxRate:0.##}%) :" : "الضريبة :";
        SubTotalText.Text = $"{subTotal:0.##}";
        TaxText.Text = $"{tax:0.##}";
        NetTotalText.Text = $"{netTotal:0.##}";

        if (paid >= netTotal)
        {
            ChangeLabelText.Text = "المتبقي :";
            RemainingOrChangeText.Text = $"{(paid - netTotal):0.##}";
            ChangeBoxBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D9F2DC"));
            ChangeBoxBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A5D9AC"));
            RemainingOrChangeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#145A28"));
        }
        else
        {
            ChangeLabelText.Text = "المستحق :";
            RemainingOrChangeText.Text = $"{(netTotal - paid):0.##}";
            ChangeBoxBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDECEC"));
            ChangeBoxBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5B7BD"));
            RemainingOrChangeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B41D2D"));
        }
    }

    private Invoice? SaveCurrentInvoiceInternal()
    {
        if (_lastSavedInvoice != null) return _lastSavedInvoice;
        if (_rows.Count == 0)
        {
            ToastService.ShowWarning("يرجى إضافة وجبة واحدة على الأقل قبل الحفظ.");
            return null;
        }

        MediaHelper.TryParseDecimal(InvoiceDiscountBox.Text, out var discount);
        MediaHelper.TryParseDecimal(PaidAmountBox.Text, out var paid);

        var settings = AppSession.CurrentSettings;
        var subTotal = _rows.Sum(r => r.LineTotal);
        var taxable = Math.Max(0m, subTotal - discount);
        var tax = settings.TaxEnabled ? Math.Round(taxable * (settings.DefaultTaxRate / 100m), 2) : 0m;
        var deliveryFee = settings.DeliveryFeeEnabled ? settings.DefaultDeliveryFee : 0m;
        var customerName = (HostMainWindow?.ActiveCustomerName ?? string.Empty).Trim();

        if (_selectedPaymentMethod == PaymentMethods.Credit &&
            (string.IsNullOrWhiteSpace(customerName) || customerName == "زبون نقدي"))
        {
            ToastService.ShowWarning("يرجى كتابة اسم العميل في الأعلى لحفظ الفاتورة الآجلة على حسابه في العملاء.");
            HostMainWindow?.FocusCustomerBox();
            return null;
        }

        var invoiceNo = _posService.GenerateNextInvoiceNumber();
        var result = _posService.SaveInvoice(
            invoiceNo,
            customerName,
            _rows.Select(r => r.Item).ToList(),
            Math.Max(0m, discount),
            tax,
            deliveryFee,
            _selectedPaymentMethod,
            Math.Max(0m, paid),
            null,
            _selectedOrderType);

        if (!result.Success || result.SavedInvoice == null)
        {
            ToastService.ShowError(result.Message);
            return null;
        }

        _lastSavedInvoice = result.SavedInvoice;
        _mostRecentSavedInvoice = result.SavedInvoice;
        InvoiceNumberBadgeText.Text = $"رقم الفاتورة: {_lastSavedInvoice.InvoiceNumber}";
        HostMainWindow?.RefreshFooterStats();
        ToastService.ShowSuccess($"تم حفظ الفاتورة {_lastSavedInvoice.InvoiceNumber} بنجاح");
        return _lastSavedInvoice;
    }

    private void SaveAndPrintButton_Click(object sender, RoutedEventArgs e)
    {
        var saved = SaveCurrentInvoiceInternal();
        if (saved != null)
        {
            if (AppSession.CurrentSettings.AutoPrintOnSave)
            {
                var res = _receiptService.PrintInvoice(saved.InvoiceId, interactiveFallback: true);
                if (!res.Success)
                    ToastService.ShowWarning(res.Message);
            }
            else
            {
                _receiptService.PrintOrPreview(saved, silentIfPrinterConfigured: false);
            }
            StartNewInvoice();
        }
    }

    private void PrintCurrentButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSavedInvoice != null)
        {
            _receiptService.PrintInvoice(_lastSavedInvoice.InvoiceId, interactiveFallback: true);
            return;
        }
        var saved = SaveCurrentInvoiceInternal();
        if (saved != null)
        {
            _receiptService.PrintOrPreview(saved, silentIfPrinterConfigured: false);
            StartNewInvoice();
        }
    }

    private void SearchInvoiceButton_Click(object sender, RoutedEventArgs e)
    {
        InvoiceSearchWindow? captured = null;
        if (WindowGuard.ShowSingleModal(Window.GetWindow(this), () => captured = new InvoiceSearchWindow()) == true
            && captured?.SelectedInvoice != null)
        {
            LoadSavedInvoiceReadOnly(captured.SelectedInvoice);
        }
    }

    private void LoadSavedInvoiceReadOnly(Invoice inv)
    {
        _lastSavedInvoice = inv;
        _rows.Clear();
        int idx = 1;
        foreach (var item in inv.Items)
            _rows.Add(new InvoiceRowViewModel { RowNumber = idx++, Item = item });

        InvoiceNumberBadgeText.Text = $"رقم الفاتورة: {inv.InvoiceNumber}";
        SetOrderType(string.IsNullOrWhiteSpace(inv.OrderType) ? "محلي" : inv.OrderType);
        if (HostMainWindow != null)
            HostMainWindow.ActiveCustomerName = inv.CustomerName;

        _isUpdatingTotals = true;
        InvoiceDiscountBox.Text = inv.DiscountAmount.ToString("0.##", CultureInfo.InvariantCulture);
        SetPaymentMethod(inv.PaymentMethod);
        PaidAmountBox.Text = inv.PaidAmount.ToString("0.##", CultureInfo.InvariantCulture);
        _isUpdatingTotals = false;

        SubTotalText.Text = inv.SubTotal.ToString("0.##", CultureInfo.InvariantCulture);
        TaxText.Text = inv.TaxAmount.ToString("0.##", CultureInfo.InvariantCulture);
        NetTotalText.Text = inv.NetTotal.ToString("0.##", CultureInfo.InvariantCulture);
        RemainingOrChangeText.Text = (inv.RemainingAmount > 0 ? inv.RemainingAmount : inv.ChangeAmount).ToString("0.##", CultureInfo.InvariantCulture);
    }
}
