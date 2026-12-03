using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class LoginWindow : Window
{
    private readonly AuthService _authService = new();
    private bool _isInitializing = true;
    private bool _isPasswordVisible;
    private bool _isSyncingPassword;

    public LoginWindow()
    {
        _isInitializing = true;
        InitializeComponent();
        _isInitializing = false;
        WindowMaximizeHelper.Attach(this);
        LoadBranding();
        StateChanged += LoginWindow_StateChanged;
        Loaded += (_, _) => UsernameBox.Focus();
    }

    private void LoginWindow_StateChanged(object? sender, EventArgs e)
    {
        bool maximized = WindowState == WindowState.Maximized;
        LoginRootBorder.Padding = maximized ? new Thickness(7) : new Thickness(0);
        LoginRootBorder.CornerRadius = maximized ? new CornerRadius(0) : new CornerRadius(14);
        if (MaximizeBtn != null)
            MaximizeBtn.Content = maximized ? "❐" : "□";
    }

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void LoadBranding()
    {
        var settings = AppSession.CurrentSettings;
        TitleBarRestaurantText.Text = settings.RestaurantName;
        RestaurantNameText.Text = settings.RestaurantName;
        SubtitleText.Text = string.IsNullOrWhiteSpace(settings.Subtitle)
            ? "نظام الكاشير وإدارة المطعم"
            : settings.Subtitle;

        bool hasCustomLogo = (!string.IsNullOrWhiteSpace(settings.LogoPath) && File.Exists(settings.LogoPath))
                             || !string.IsNullOrWhiteSpace(settings.LogoBase64);
        if (hasCustomLogo)
        {
            LogoImage.Source = MediaHelper.LoadSafeImage(settings.LogoPath, MediaHelper.DefaultLogoPath, settings.LogoBase64);
            CustomLogoFrame.Visibility = Visibility.Visible;
            DefaultBrandEmblem.Visibility = Visibility.Collapsed;
        }
        else
        {
            CustomLogoFrame.Visibility = Visibility.Collapsed;
            DefaultBrandEmblem.Visibility = Visibility.Visible;
        }

        HeroImage.Source = MediaHelper.LoadSafeImage(settings.HeroImagePath, MediaHelper.DefaultHeroPath, settings.HeroImageBase64);
    }

    private static bool IsInteractiveOrigin(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase || source is TextBox || source is PasswordBox)
                return true;
            source = VisualTreeHelper.GetParent(source);
        }
        return false;
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (IsInteractiveOrigin(e.OriginalSource as DependencyObject))
            return;

        if (e.ClickCount == 2)
        {
            MaximizeBtn_Click(sender, e);
            return;
        }

        if (e.LeftButton == MouseButtonState.Pressed && WindowState == WindowState.Normal)
        {
            try { DragMove(); } catch { }
        }
    }

    private void MaximizeBtn_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void UsernameBorder_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!UsernameBox.IsKeyboardFocusWithin)
            UsernameBox.Focus();
    }

    private void PasswordBorder_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (IsInteractiveOrigin(e.OriginalSource as DependencyObject))
            return;
        if (_isPasswordVisible) PasswordVisibleBox.Focus();
        else PasswordBox.Focus();
    }

    private void UsernameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing || UsernamePlaceholder == null || UsernameBox == null) return;
        UsernamePlaceholder.Visibility = string.IsNullOrEmpty(UsernameBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || PasswordBox == null || PasswordVisibleBox == null || PasswordPlaceholder == null) return;
        if (!_isSyncingPassword)
        {
            _isSyncingPassword = true;
            PasswordVisibleBox.Text = PasswordBox.Password;
            _isSyncingPassword = false;
        }
        PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordBox.Password) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PasswordVisibleBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing || PasswordBox == null || PasswordVisibleBox == null || PasswordPlaceholder == null) return;
        if (!_isSyncingPassword)
        {
            _isSyncingPassword = true;
            PasswordBox.Password = PasswordVisibleBox.Text;
            _isSyncingPassword = false;
        }
        PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordVisibleBox.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void TogglePasswordBtn_Click(object sender, RoutedEventArgs e)
    {
        _isPasswordVisible = !_isPasswordVisible;
        if (_isPasswordVisible)
        {
            _isSyncingPassword = true;
            PasswordVisibleBox.Text = PasswordBox.Password;
            _isSyncingPassword = false;
            PasswordBox.Visibility = Visibility.Collapsed;
            PasswordVisibleBox.Visibility = Visibility.Visible;
            if (TryFindResource("IconEyeOff") is Geometry eyeOffGeo)
                EyeIconPath.Data = eyeOffGeo;
            PasswordVisibleBox.Focus();
            PasswordVisibleBox.CaretIndex = PasswordVisibleBox.Text.Length;
        }
        else
        {
            _isSyncingPassword = true;
            PasswordBox.Password = PasswordVisibleBox.Text;
            _isSyncingPassword = false;
            PasswordVisibleBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
            if (TryFindResource("IconEye") is Geometry eyeGeo)
                EyeIconPath.Data = eyeGeo;
            PasswordBox.Focus();
        }
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e) => AttemptLogin();

    private void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AttemptLogin();
    }

    private void AttemptLogin()
    {
        ErrorText.Visibility = Visibility.Collapsed;
        var username = UsernameBox.Text.Trim();
        var password = _isPasswordVisible ? PasswordVisibleBox.Text : PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ErrorText.Text = "✕ يرجى إدخال اسم المستخدم وكلمة المرور بشكل صحيح";
            ErrorText.Visibility = Visibility.Visible;
            if (string.IsNullOrWhiteSpace(username)) UsernameBox.Focus();
            else if (_isPasswordVisible) PasswordVisibleBox.Focus();
            else PasswordBox.Focus();
            return;
        }

        var user = _authService.Authenticate(username, password);
        if (user == null)
        {
            ErrorText.Text = "✕ اسم المستخدم أو كلمة المرور غير صحيحة";
            ErrorText.Visibility = Visibility.Visible;
            PasswordBox.Clear();
            PasswordVisibleBox.Clear();
            if (_isPasswordVisible) PasswordVisibleBox.Focus();
            else PasswordBox.Focus();
            return;
        }

        DialogResult = true;
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
