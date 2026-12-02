using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Controls;
using RestaurantPOS.Data;
using RestaurantPOS.Models;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class UsersView : UserControl, IRefreshableView
{
    private readonly AuthService _authService = new();
    private int _editingUserId = 0;
    private bool _isInitializing = true;

    public UsersView()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        RefreshData();
    }

    public void RefreshData()
    {
        ApplyRoleLayout();
        if (AppSession.IsAdmin)
        {
            LoadData();
        }
    }

    private void ApplyRoleLayout()
    {
        bool isAdmin = AppSession.IsAdmin;
        AdminBannerActions.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        AdminUsersPanel.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        CashierPasswordPanel.Visibility = isAdmin ? Visibility.Collapsed : Visibility.Visible;

        if (!isAdmin && AppSession.CurrentUser != null)
        {
            CashierAccountInfoText.Text =
                $"رقم المستخدم: {AppSession.CurrentUser.UserId}  |  الاسم: {AppSession.CurrentUser.DisplayName}  |  الدور: {AppSession.CurrentUser.RoleArabic}";
        }
    }

    private void LoadData()
    {
        var users = _authService.GetAllUsers();
        UsersGrid.ItemsSource = users;
        using var db = new AppDbContext();
        AuditGrid.ItemsSource = db.AuditLogs.AsNoTracking().OrderByDescending(a => a.CreatedAt).Take(100).ToList();

        if (users.Count > 0)
        {
            var selected = users.FirstOrDefault(u => u.UserId == _editingUserId) ?? users[0];
            UsersGrid.SelectedItem = selected;
            PopulateSelectedUser(selected);
        }
        else
        {
            _editingUserId = 0;
            UserFormTitle.Text = "تعديل بيانات المستخدم";
            UserNumberBadgeText.Text = "لا يوجد مستخدمون محددون";
            UsernameBox.Clear();
            DisplayNameBox.Clear();
        }
    }

    private void PopulateSelectedUser(User u)
    {
        _editingUserId = u.UserId;
        UserFormTitle.Text = $"تعديل المستخدم: {u.Username}";
        UserNumberBadgeText.Text = $"رقم المستخدم: {u.UserId}";
        UsernameBox.Text = u.Username;
        UsernameBox.IsReadOnly = true;
        DisplayNameBox.Text = u.DisplayName;
        PasswordBox.Clear();
        ConfirmPasswordBox.Clear();
        RoleCombo.SelectedIndex = u.Role == UserRole.Admin ? 1 : 0;
        IsActiveCheck.IsChecked = u.IsActive;
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => RefreshData();

    private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || !AppSession.IsAdmin || UsersGrid.SelectedItem is not User u) return;
        PopulateSelectedUser(u);
    }

    private void SaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdmin)
        {
            ToastService.ShowError("إدارة المستخدمين متاحة لمدير النظام فقط.");
            return;
        }

        if (_editingUserId <= 0)
        {
            ToastService.ShowInfo("اختر مستخدمًا من الجدول أولاً لتعديل بياناته.");
            return;
        }

        var role = RoleCombo.SelectedIndex == 1 ? UserRole.Admin : UserRole.Cashier;
        var password = PasswordBox.Password;
        var confirm = ConfirmPasswordBox.Password;

        if (!string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(confirm))
        {
            if (password.Length < 4)
            {
                ToastService.ShowWarning("كلمة المرور الجديدة يجب أن لا تقل عن 4 أحرف أو أرقام.");
                return;
            }
            if (password != confirm)
            {
                ToastService.ShowWarning("كلمة المرور وتأكيدها غير متطابقين.");
                return;
            }
        }

        var res = _authService.UpdateUser(_editingUserId, DisplayNameBox.Text, role, IsActiveCheck.IsChecked == true, password);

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

    private void ChangeUserPasswordBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdmin) return;
        if (UsersGrid.SelectedItem is not User u)
        {
            ToastService.ShowInfo("اختر مستخدمًا من الجدول أولاً لتغيير كلمة مروره.");
            return;
        }

        var prompt = new InputPromptWindow($"تغيير كلمة مرور: {u.DisplayName}", "أدخل كلمة المرور الجديدة (4 أحرف على الأقل):")
        {
            Owner = Window.GetWindow(this)
        };
        if (prompt.ShowDialog() != true) return;

        var res = _authService.ResetUserPassword(u.UserId, prompt.InputText);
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

    private void ToggleActiveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdmin) return;
        if (UsersGrid.SelectedItem is not User u)
        {
            ToastService.ShowInfo("اختر مستخدمًا من الجدول أولاً.");
            return;
        }

        var actionWord = u.IsActive ? "تعطيل" : "تفعيل";
        if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), $"{actionWord} حساب",
            $"هل تريد {actionWord} حساب المستخدم «{u.DisplayName}»؟"))
            return;

        var res = _authService.ToggleUserActive(u.UserId);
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

    private void ChangeOwnPasswordBtn_Click(object sender, RoutedEventArgs e)
    {
        if (OwnNewPassBox.Password != OwnConfirmPassBox.Password)
        {
            ToastService.ShowWarning("كلمة المرور الجديدة وتأكيدها غير متطابقين.");
            return;
        }

        var res = _authService.ChangeOwnPassword(OwnCurrentPassBox.Password, OwnNewPassBox.Password);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            OwnCurrentPassBox.Clear();
            OwnNewPassBox.Clear();
            OwnConfirmPassBox.Clear();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }
}
