using System.Windows;
using System.Windows.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class SuppliersView : UserControl, IRefreshableView
{
    private readonly InventoryAndPurchaseService _service = new();
    private int _editingId = 0;
    private bool _isInitializing = true;

    public SuppliersView()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        RefreshData();
    }

    public void RefreshData()
    {
        var list = _service.GetSuppliers();
        var q = SearchBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(q))
        {
            list = list.Where(s => s.Name.Contains(q) || (s.Phone != null && s.Phone.Contains(q))).ToList();
        }
        SuppliersGrid.ItemsSource = list;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) RefreshData();
    }

    private void SuppliersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || SuppliersGrid.SelectedItem is not Supplier s) return;
        _editingId = s.SupplierId;
        FormHeaderText.Text = $"تعديل المورد: {s.Name}";
        NameBox.Text = s.Name;
        PhoneBox.Text = s.Phone ?? string.Empty;
        AddressBox.Text = s.Address ?? string.Empty;
        NotesBox.Text = s.Notes ?? string.Empty;
        IsActiveCheck.IsChecked = s.IsActive;
    }

    private void NewBtn_Click(object sender, RoutedEventArgs e)
    {
        _editingId = 0;
        FormHeaderText.Text = "إضافة مورد جديد";
        NameBox.Clear();
        PhoneBox.Clear();
        AddressBox.Clear();
        NotesBox.Clear();
        IsActiveCheck.IsChecked = true;
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        var res = _service.SaveSupplier(new Supplier
        {
            SupplierId = _editingId,
            Name = NameBox.Text,
            Phone = PhoneBox.Text,
            Address = AddressBox.Text,
            Notes = NotesBox.Text,
            IsActive = IsActiveCheck.IsChecked == true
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

    private void PrintSupplierStatementBtn_Click(object sender, RoutedEventArgs e)
    {
        var target = SuppliersGrid.SelectedItem as Supplier;
        if (target == null && _editingId > 0)
            target = _service.GetSuppliers().FirstOrDefault(s => s.SupplierId == _editingId);

        if (target == null)
        {
            ToastService.ShowWarning("يرجى اختيار مورد من الجدول أولاً لمعاينة وطباعة كشف حسابه.");
            return;
        }

        var purchases = _service.GetSupplierPurchases(target.SupplierId);
        WindowGuard.ShowSingleModal(Window.GetWindow(this), () => new LargeDocumentPreviewWindow(
            $"كشف حساب المورد — {target.Name}",
            $"كشف حساب المورد {target.Name}",
            () => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreateSupplierStatementRequest(target, purchases))));
    }
}
