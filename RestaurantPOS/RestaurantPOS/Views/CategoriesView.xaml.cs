using System.Windows;
using System.Windows.Controls;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class CategoriesView : UserControl, IRefreshableView
{
    private readonly CategoryService _service = new();
    private int _editingId = 0;
    private bool _isInitializing = true;

    public CategoriesView()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        bool isAdmin = AppSession.IsAdmin;
        AdminNotice.Visibility = isAdmin ? Visibility.Collapsed : Visibility.Visible;
        ActionsPanel.IsEnabled = isAdmin;
        NameBox.IsReadOnly = !isAdmin;
        RefreshData();
    }

    public void RefreshData()
    {
        CategoriesGrid.ItemsSource = _service.GetCategories(includeInactive: true, SearchBox.Text);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitializing) RefreshData();
    }
    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => RefreshData();

    private void CategoriesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || CategoriesGrid.SelectedItem is not Category c) return;
        _editingId = c.CategoryId;
        FormHeaderText.Text = $"تعديل التصنيف: {c.Name}";
        NameBox.Text = c.Name;
        OrderBox.Text = c.DisplayOrder.ToString();
        IsActiveCheck.IsChecked = c.IsActive;
    }

    private void NewBtn_Click(object sender, RoutedEventArgs e)
    {
        _editingId = 0;
        FormHeaderText.Text = "إضافة تصنيف جديد";
        NameBox.Clear();
        OrderBox.Text = "1";
        IsActiveCheck.IsChecked = true;
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        int.TryParse(MediaHelper.NormalizeDigits(OrderBox.Text), out var order);
        var res = _service.SaveCategory(new Category
        {
            CategoryId = _editingId,
            Name = NameBox.Text,
            DisplayOrder = Math.Max(1, order),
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

    private void ToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_editingId == 0)
        {
            ToastService.ShowWarning("اختر تصنيفًا من الجدول أولاً.");
            return;
        }
        if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), "تأكيد الحالة", "هل تريد تغيير حالة تفعيل هذا التصنيف؟"))
            return;

        var res = _service.ToggleCategoryActive(_editingId);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            NewBtn_Click(sender, e);
            RefreshData();
        }
        else
        {
            ToastService.ShowError(res.Message);
        }
    }
}
