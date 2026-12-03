using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Win32;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class ProductsView : UserControl, IRefreshableView
{
    private readonly InventoryAndPurchaseService _service = new();
    private int _editingProductId = 0;

    private record IconOptionItem(string Key, string Label);
    private bool _isInitializing = true;
    private bool _isLoadingForm = true;

    public ProductsView()
    {
        _isInitializing = true;
        _isLoadingForm = true;
        InitializeComponent();
        _isInitializing = false;
        _isLoadingForm = false;
        InitializeIconOptions();
        ApplyPermissions();
        RefreshData();
        PrepareNewProduct();
    }

    private void InitializeIconOptions()
    {
        var items = new List<IconOptionItem> { new(string.Empty, "تلقائي حسب اسم الوجبة") };
        items.AddRange(MealIconHelper.Options.Select(o => new IconOptionItem(o.Key, o.Label)));
        IconCombo.ItemsSource = items;
        IconCombo.SelectedIndex = 0;
    }

    public void RefreshData()
    {
        LoadCategories();
        LoadProducts();
    }

    private void ApplyPermissions()
    {
        bool isAdmin = AppSession.IsAdmin;
        AdminOnlyNotice.Visibility = isAdmin ? Visibility.Collapsed : Visibility.Visible;
        ActionButtonsGrid.IsEnabled = isAdmin;
        HeaderNewProductBtn.IsEnabled = isAdmin;
        AddCategoryBtn.IsEnabled = isAdmin;
        BrowseImageBtn.IsEnabled = isAdmin;
        PriceBox.IsReadOnly = !isAdmin;
        NameBox.IsReadOnly = !isAdmin;
        CodeBox.IsReadOnly = !isAdmin;
    }

    private void LoadCategories()
    {
        var cats = _service.GetCategories();
        CategoryCombo.ItemsSource = cats;
        if (cats.Count > 0 && CategoryCombo.SelectedIndex < 0) CategoryCombo.SelectedIndex = 0;

        var selectedFilterId = (FilterCategoryCombo.SelectedItem as Category)?.CategoryId ?? 0;
        var filterList = new List<Category> { new() { CategoryId = 0, Name = "كل التصنيفات" } };
        filterList.AddRange(cats);
        FilterCategoryCombo.ItemsSource = filterList;
        FilterCategoryCombo.SelectedItem = filterList.FirstOrDefault(c => c.CategoryId == selectedFilterId) ?? filterList[0];
    }

    private void LoadProducts()
    {
        int? catId = (FilterCategoryCombo.SelectedItem as Category)?.CategoryId;
        bool includeInactive = ShowInactiveCheck.IsChecked == true;
        ProductsGrid.ItemsSource = _service.GetProducts(includeInactive, SearchBox.Text, catId);
    }

    private void PrepareNewProduct()
    {
        _isLoadingForm = true;
        _editingProductId = 0;
        ProductsGrid.SelectedItem = null;
        FormHeaderText.Text = "إضافة صنف جديد وتحديد السعر";
        CodeBox.Text = _service.GenerateNextProductCode();
        NameBox.Clear();
        PriceBox.Clear();
        UnitBox.Text = "وجبة";
        TaxRateBox.Text = "0";
        ReorderBox.Text = "10";
        StockBox.Text = "50";
        StockBox.IsEnabled = AppSession.IsAdmin;
        ImagePathBox.Clear();
        IsActiveCheck.IsChecked = true;
        IconCombo.SelectedValue = string.Empty;
        _isLoadingForm = false;
        UpdateIconPreview();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) LoadProducts();
    }
    private void FilterCategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitializing) LoadProducts();
    }
    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (!_isInitializing) LoadProducts();
    }

    private void ProductsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || ProductsGrid.SelectedItem is not Product p) return;
        _isLoadingForm = true;
        _editingProductId = p.ProductId;
        FormHeaderText.Text = $"تعديل الصنف: {p.Code}";
        CodeBox.Text = p.Code;
        NameBox.Text = p.Name;
        PriceBox.Text = p.Price.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        UnitBox.Text = p.Unit;
        TaxRateBox.Text = p.TaxRate.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        ReorderBox.Text = p.ReorderLevel.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        StockBox.Text = p.CurrentStock.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        StockBox.IsEnabled = false;
        ImagePathBox.Text = p.ImagePath ?? string.Empty;
        IsActiveCheck.IsChecked = p.IsActive;
        IconCombo.SelectedValue = string.IsNullOrWhiteSpace(p.IconKey) ? string.Empty : p.IconKey;

        if (CategoryCombo.ItemsSource is IEnumerable<Category> cats)
        {
            CategoryCombo.SelectedItem = cats.FirstOrDefault(c => c.CategoryId == p.CategoryId);
        }
        _isLoadingForm = false;
        UpdateIconPreview();
    }

    private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isLoadingForm) UpdateIconPreview();
    }

    private void CategoryCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoadingForm) UpdateIconPreview();
    }

    private void IconCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isLoadingForm) UpdateIconPreview();
    }

    private void UpdateIconPreview()
    {
        if (PreviewIconPath == null || PreviewIconBorder == null) return;
        var catName = (CategoryCombo.SelectedItem as Category)?.Name;
        var explicitKey = IconCombo.SelectedValue as string;
        PreviewIconPath.Data = MealIconHelper.GetGeometry(NameBox.Text, catName, explicitKey);
        PreviewIconPath.Fill = MealIconHelper.GetForegroundBrush(NameBox.Text, catName, explicitKey);
        PreviewIconBorder.Background = MealIconHelper.GetBackgroundBrush(NameBox.Text, catName, explicitKey);
        PreviewIconBorder.BorderBrush = MealIconHelper.GetBorderBrush(NameBox.Text, catName, explicitKey);
    }

    private void AddCategoryBtn_Click(object sender, RoutedEventArgs e)
    {
        var prompt = new InputPromptWindow("إضافة تصنيف", "أدخل اسم التصنيف الجديد:") { Owner = Window.GetWindow(this) };
        if (prompt.ShowDialog() != true || string.IsNullOrWhiteSpace(prompt.InputText)) return;
        var res = _service.AddCategory(prompt.InputText);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            LoadCategories();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void BrowseImageBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "ملفات الصور|*.jpg;*.jpeg;*.png;*.bmp",
            Title = "اختر صورة الوجبة"
        };
        if (dlg.ShowDialog() == true)
        {
            var copied = MediaHelper.CopyImageToMedia(dlg.FileName, "product");
            if (copied != null) ImagePathBox.Text = copied;
        }
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            ToastService.ShowWarning("أدخل اسم الوجبة أو الصنف أولاً.");
            NameBox.Focus();
            return;
        }

        if (CategoryCombo.SelectedItem is not Category cat)
        {
            ToastService.ShowWarning("اختر تصنيفًا صحيحًا.");
            return;
        }

        if (!MediaHelper.TryParseDecimal(PriceBox.Text, out var price) || price <= 0)
        {
            ToastService.ShowWarning("يرجى تحديد سعر صحيح أكبر من صفر للصنف.");
            PriceBox.Focus();
            return;
        }

        MediaHelper.TryParseDecimal(TaxRateBox.Text, out var tax);
        MediaHelper.TryParseDecimal(ReorderBox.Text, out var reorder);
        MediaHelper.TryParseDecimal(StockBox.Text, out var stock);

        var selectedIconKey = IconCombo.SelectedValue as string;
        var model = new Product
        {
            ProductId = _editingProductId,
            Code = CodeBox.Text,
            Name = NameBox.Text,
            CategoryId = cat.CategoryId,
            Price = price,
            Unit = UnitBox.Text,
            TaxRate = tax,
            ReorderLevel = reorder,
            CurrentStock = stock,
            ImagePath = string.IsNullOrWhiteSpace(ImagePathBox.Text) ? null : ImagePathBox.Text,
            IconKey = MealIconHelper.ResolveIconKey(NameBox.Text, cat.Name, selectedIconKey),
            IsActive = IsActiveCheck.IsChecked == true
        };

        var res = _service.SaveProduct(model);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            LoadProducts();
            PrepareNewProduct();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void NewBtn_Click(object sender, RoutedEventArgs e)
    {
        PrepareNewProduct();
        NameBox.Focus();
        ToastService.ShowInfo("أدخل اسم الصنف الجديد وحدد السعر ثم اضغط حفظ.");
    }

    private void QuickPriceBtn_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsGrid.SelectedItem is not Product selected)
        {
            ToastService.ShowInfo("اختر صنفًا من الجدول لتغيير سعره.");
            return;
        }

        var prompt = new InputPromptWindow($"تغيير سعر: {selected.Name}", "أدخل السعر الجديد:", selected.Price.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))
        {
            Owner = Window.GetWindow(this)
        };
        if (prompt.ShowDialog() != true) return;

        if (!MediaHelper.TryParseDecimal(prompt.InputText, out var newPrice) || newPrice < 0)
        {
            ToastService.ShowWarning("أدخل سعرًا صحيحًا.");
            return;
        }

        var res = _service.UpdateProductPrice(selected.ProductId, newPrice);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            LoadProducts();
            PriceBox.Text = newPrice.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void ToggleActiveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_editingProductId == 0)
        {
            ToastService.ShowInfo("اختر صنفًا من الجدول أولاً.");
            return;
        }

        if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), "تغيير حالة الصنف",
            "سيتم تغيير حالة الصنف (إيقاف/تفعيل) دون التأثير على الفواتير السابقة. هل تريد المتابعة؟"))
            return;

        var res = _service.ToggleProductActive(_editingProductId);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            LoadProducts();
            PrepareNewProduct();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void PrintMenuBtn_Click(object sender, RoutedEventArgs e)
    {
        var list = (ProductsGrid.ItemsSource as IEnumerable<Product>)?.ToList() ?? new List<Product>();
        if (list.Count == 0)
        {
            ToastService.ShowInfo("لا توجد أصناف للطباعة.");
            return;
        }

        // Only this button prints a full-page Large A4 Products Invoice/Sheet
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeProductsPrintWindow(list));
    }
}
