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
                $"رقم المستخدم: {AppSession.CurrentUser.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture)}  |  الاسم: {AppSession.CurrentUser.DisplayName}  |  الدور: {AppSession.CurrentUser.RoleArabic}";
        }
    }

    private void LoadData()
    {
        var users = _authService.GetAllUsers();
        UsersGrid.ItemsSource = users;
        using var db = new AppDbContext();
        AuditGrid.ItemsSource = db.AuditLogs.AsNoTracking().OrderByDescending(a => a.CreatedAt).Take(100).ToList();

        if (_editingUserId > 0)
        {
            var selected = users.FirstOrDefault(u => u.UserId == _editingUserId);
            if (selected != null)
            {
                _isInitializing = true;
                UsersGrid.SelectedItem = selected;
                _isInitializing = false;
                PopulateSelectedUser(selected);
                return;
            }
        }

        PrepareNewUserForm(users);
    }

    private void PrepareNewUserForm(List<User>? users = null)
    {
        users ??= _authService.GetAllUsers();
        _editingUserId = 0;
        var nextId = users.Count > 0 ? users.Max(u => u.UserId) + 1 : 1;
        var nextIdStr = nextId.ToString(System.Globalization.CultureInfo.InvariantCulture);

        UserFormTitle.Text = "إضافة مستخدم جديد";
        UserNumberBadgeText.Text = $"رقم المستخدم الجديد: {nextIdStr}";
        PasswordLabelText.Text = "كلمة المرور:";
        ConfirmPasswordLabelText.Text = "تأكيد كلمة المرور:";
        UsernameBox.Text = nextIdStr;
        UsernameBox.IsReadOnly = false;
        DisplayNameBox.Clear();
        PasswordBox.Clear();
        ConfirmPasswordBox.Clear();
        RoleCombo.SelectedIndex = 0;
        IsActiveCheck.IsChecked = true;
    }

    private void PopulateSelectedUser(User u)
    {
        _editingUserId = u.UserId;
        UserFormTitle.Text = $"تعديل المستخدم: {u.Username}";
        UserNumberBadgeText.Text = $"رقم المستخدم: {u.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        PasswordLabelText.Text = "كلمة المرور الجديدة (اختياري):";
        ConfirmPasswordLabelText.Text = "تأكيد كلمة المرور الجديدة:";
        UsernameBox.Text = u.Username;
        UsernameBox.IsReadOnly = true;
        DisplayNameBox.Text = u.DisplayName;
        PasswordBox.Clear();
        ConfirmPasswordBox.Clear();
        RoleCombo.SelectedIndex = u.Role == UserRole.Admin ? 1 : 0;
        IsActiveCheck.IsChecked = u.IsActive;
    }

    private void RefreshBtn_Click(object sender, RoutedEventArgs e) => RefreshData();

    private void NewBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdmin) return;
        _isInitializing = true;
        UsersGrid.SelectedItem = null;
        _isInitializing = false;
        PrepareNewUserForm();
        UsernameBox.Focus();
    }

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

        var role = RoleCombo.SelectedIndex == 1 ? UserRole.Admin : UserRole.Cashier;
        var password = PasswordBox.Password;
        var confirm = ConfirmPasswordBox.Password;

        if (_editingUserId == 0)
        {
            if (string.IsNullOrWhiteSpace(UsernameBox.Text) || string.IsNullOrWhiteSpace(DisplayNameBox.Text))
            {
                ToastService.ShowWarning("يرجى إدخال اسم الدخول والاسم الكامل للمستخدم الجديد.");
                return;
            }
            if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
            {
                ToastService.ShowWarning("يجب إدخال كلمة مرور لا تقل عن 4 أحرف أو أرقام.");
                return;
            }
            if (password != confirm)
            {
                ToastService.ShowWarning("كلمة المرور وتأكيدها غير متطابقين.");
                return;
            }
        }
        else if (!string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(confirm))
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

        (bool Success, string Message) res = _editingUserId == 0
            ? _authService.CreateUser(UsernameBox.Text, password, DisplayNameBox.Text, role)
            : _authService.UpdateUser(_editingUserId, DisplayNameBox.Text, role, IsActiveCheck.IsChecked == true, password);

        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            _editingUserId = 0;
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
