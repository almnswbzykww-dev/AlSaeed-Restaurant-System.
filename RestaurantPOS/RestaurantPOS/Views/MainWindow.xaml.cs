using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RestaurantPOS.Controls;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, UserControl> _viewCache = new();
    private readonly DispatcherTimer _statusTimer;
    private bool _isLoggingOut;
    private string _currentRoute = "Cashier";

    public string ActiveCustomerName
    {
        get => BannerCustomerBox.Text;
        set => BannerCustomerBox.Text = value;
    }

    public void FocusCustomerBox() => BannerCustomerBox.Focus();

    public MainWindow()
    {
        InitializeComponent();
        WindowMaximizeHelper.Attach(this);
        ApplySessionInfo();
        ApplyRolePermissions();

        _statusTimer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromSeconds(1) };
        _statusTimer.Tick += (_, _) => UpdateBannerClock();
        UpdateBannerClock();
        _statusTimer.Start();

        NavigateTo(AppSession.GetDefaultStartRoute());

        AppSession.SettingsChanged += OnSettingsUpdated;
        AppSession.ShiftChanged += UpdateShiftBadge;
        StateChanged += MainWindow_StateChanged;
        Closed += MainWindow_Closed;
        SyncMaximizedFrame();
    }

    private void OnSettingsUpdated()
    {
        ApplySessionInfo();
        ApplyRolePermissions();
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _statusTimer.Stop();
        AppSession.SettingsChanged -= OnSettingsUpdated;
        AppSession.ShiftChanged -= UpdateShiftBadge;
        if (_isLoggingOut)
        {
            Application.Current.Dispatcher.BeginInvoke(() => App.ShowLoginFlow());
        }
        else
        {
            Application.Current.Shutdown();
        }
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e) => SyncMaximizedFrame();

    private void SyncMaximizedFrame()
    {
        bool maximized = WindowState == WindowState.Maximized;
        MaximizeBtn.Content = maximized ? "❐" : "□";
        RootFrameBorder.Padding = maximized ? new Thickness(7) : new Thickness(0);
        RootFrameBorder.CornerRadius = maximized ? new CornerRadius(0) : new CornerRadius(10);
    }

    private static bool IsInteractiveOrigin(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase || source is TextBox)
                return true;
            source = System.Windows.Media.VisualTreeHelper.GetParent(source);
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

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeBtn_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        SyncMaximizedFrame();
    }

    private void CloseAppBtn_Click(object sender, RoutedEventArgs e)
    {
        if (ConfirmDialogWindow.Ask(this, "إغلاق البرنامج", "هل تريد إغلاق نظام مطعم السعيد؟"))
        {
            Close();
        }
    }

    private void ClearCustomerBtn_Click(object sender, RoutedEventArgs e)
    {
        BannerCustomerBox.Clear();
        BannerCustomerBox.Focus();
    }

    private void RefreshPageBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            new SettingsService().GetSettings();
            ApplySessionInfo();
            if (_viewCache.TryGetValue(_currentRoute, out var view) && view is IRefreshableView refreshable)
            {
                refreshable.RefreshData();
            }
            ToastService.ShowSuccess("تم تحديث الصفحة والبيانات بنجاح.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("MainWindow.RefreshPageBtn_Click", ex);
            ToastService.ShowError($"تعذر تحديث الصفحة: {ex.Message}");
        }
    }

    private void MoreModulesToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        bool expanded = ExtraModulesPanel.Visibility == Visibility.Visible;
        ExtraModulesPanel.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
        MoreModulesLabel.Text = expanded ? "باقي الأقسام ▾" : "إخفاء الأقسام ▴";
    }

    private void ApplySessionInfo()
    {
        var s = AppSession.CurrentSettings;
        Title = $"{s.RestaurantName} - {s.Subtitle}";
        BannerRestaurantNameText.Text = s.RestaurantName;
        BannerSubtitleText.Text = s.Subtitle;

        var logo = MediaHelper.LoadSafeImage(s.LogoPath, MediaHelper.DefaultLogoPath, s.LogoBase64);
        var hero = MediaHelper.LoadSafeImage(s.HeroImagePath, MediaHelper.DefaultHeroPath, s.HeroImageBase64);
        HeaderLogoImage.Source = logo;
        HeaderHeroImage.Source = hero;
        SidebarPromoImage.Source = hero;

        BannerCashierText.Text = AppSession.CurrentCashierName;
        UpdateBannerClock();
        UpdateShiftBadge();
        RefreshFooterStats();
    }

    private void UpdateBannerClock()
    {
        var now = DateTime.Now;
        BannerDateText.Text = now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        BannerTimeText.Text = AppSession.FormatArabicTime12H(now);
    }

    public void RefreshFooterStats()
    {
        // Bottom footer displays fixed attribution badge: برمجة وتطوير المهندس/ زكريا العزعزي
    }

    private void UpdateShiftBadge()
    {
        if (AppSession.ActiveShift != null)
        {
            var openStr = AppSession.FormatArabicDateTime12H(AppSession.ActiveShift.OpenedAt);
            HeaderShiftBtn.Content = "الوردية: مفتوحة (إغلاق)";
            HeaderShiftBtn.ToolTip = $"مفتوحة للكاشير: {AppSession.ActiveShift.CashierName} | {openStr}";
        }
        else
        {
            HeaderShiftBtn.Content = "الوردية: مغلقة (فتح)";
            HeaderShiftBtn.ToolTip = "اضغط لفتح وردية كاشير جديدة";
        }
    }

    private static Visibility RouteVis(string route)
        => (AppSession.IsAdmin || AppSession.CanAccessRoute(route)) ? Visibility.Visible : Visibility.Collapsed;

    private void ApplyRolePermissions()
    {
        NavDashboardBtn.Visibility = RouteVis("Dashboard");
        NavCashierBtn.Visibility = RouteVis("Cashier");
        NavProductsBtn.Visibility = RouteVis("Products");
        NavSalesBtn.Visibility = RouteVis("Sales");
        NavReportsBtn.Visibility = RouteVis("Reports");
        NavSettingsBtn.Visibility = RouteVis("Settings");

        NavInvoicesBtn.Visibility = RouteVis("Invoices");
        NavCategoriesBtn.Visibility = RouteVis("Categories");
        NavExpensesBtn.Visibility = RouteVis("Expenses");
        NavPurchasesBtn.Visibility = RouteVis("Purchases");
        NavInventoryBtn.Visibility = RouteVis("Inventory");
        NavCustomersBtn.Visibility = RouteVis("Customers");
        NavSuppliersBtn.Visibility = RouteVis("Suppliers");
        NavShiftsBtn.Visibility = RouteVis("Shifts");
        NavUsersBtn.Visibility = RouteVis("Users");

        bool anyExtraVisible = ExtraModulesPanel.Children
            .OfType<Button>()
            .Any(b => b.Visibility == Visibility.Visible);
        MoreModulesToggleBtn.Visibility = anyExtraVisible ? Visibility.Visible : Visibility.Collapsed;
        if (!anyExtraVisible)
        {
            ExtraModulesPanel.Visibility = Visibility.Collapsed;
        }
    }

    public void ResetAfterDataClear()
    {
        _viewCache.Clear();
        BannerCustomerBox.Clear();
        RefreshFooterStats();
        UpdateShiftBadge();
        NavigateTo("Settings");
    }

    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string route)
        {
            NavigateTo(route);
        }
    }

    public void NavigateTo(string route)
    {
        if (!AppSession.CanAccessRoute(route))
        {
            ToastService.ShowError("هذه الشاشة غير متاحة حسب صلاحيات الكاشير المحددة من مدير النظام.");
            return;
        }

        // Single-instance view cache: focuses existing view & refreshes live SQLite data without creating duplicates
        try
        {
            if (!_viewCache.TryGetValue(route, out var view))
            {
                view = route switch
                {
                    "Dashboard" => CreateWelcomeView(),
                    "Cashier" => new CashierPosView(),
                    "Products" => new ProductsView(),
                    "Categories" => new CategoriesView(),
                    "Invoices" => new InvoicesView(),
                    "Sales" => new SalesView(),
                    "Customers" => new CustomersView(),
                    "Inventory" => new InventoryView(),
                    "Purchases" => new PurchasesView(),
                    "Suppliers" => new SuppliersView(),
                    "Expenses" => new ExpensesView(),
                    "Reports" => new ReportsView(),
                    "Shifts" => new ShiftsView(),
                    "Users" => new UsersView(),
                    "Settings" => new SettingsView(),
                    _ => CreateWelcomeView()
                };
                _viewCache[route] = view;
            }
            else if (view is IRefreshableView refreshable)
            {
                refreshable.RefreshData();
            }

            MainContentHost.Content = view;
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"MainWindow.NavigateTo({route})", ex);
            ToastService.ShowError($"تعذر فتح شاشة «{route}»: {ex.Message}");
            return;
        }

        _currentRoute = route;

        foreach (var child in NavStackPanel.Children.OfType<Button>())
        {
            child.Tag = string.Equals(child.CommandParameter?.ToString(), route, StringComparison.Ordinal)
                ? "Active"
                : null;
        }
        foreach (var child in ExtraModulesPanel.Children.OfType<Button>())
        {
            child.Tag = string.Equals(child.CommandParameter?.ToString(), route, StringComparison.Ordinal)
                ? "Active"
                : null;
        }

        BannerCustomerCard.Visibility = route == "Cashier" ? Visibility.Visible : Visibility.Collapsed;

        WindowTitleText.Text = route switch
        {
            "Dashboard" => "الرئيسية",
            "Cashier" => "الفواتير",
            "Products" => "الأصناف",
            "Categories" => "التصنيفات",
            "Invoices" => "سجل الفواتير",
            "Sales" => "المبيعات",
            "Customers" => "العملاء",
            "Inventory" => "المخزون",
            "Purchases" => "المشتريات",
            "Suppliers" => "الموردون",
            "Expenses" => "المصروفات",
            "Reports" => "التقارير",
            "Shifts" => "الورديات",
            "Users" => "المستخدمون",
            "Settings" => "الإعدادات",
            _ => "الفواتير"
        };

        RefreshFooterStats();
    }

    private WelcomeView CreateWelcomeView() => new();

    private void HeaderShiftBtn_Click(object sender, RoutedEventArgs e)
    {
        bool isOpening = AppSession.ActiveShift == null;
        if (WindowGuard.ShowSingleModal(this, () => new ShiftDialogWindow(isOpening)) == true
            && _viewCache.TryGetValue(_currentRoute, out var cur)
            && cur is IRefreshableView r)
        {
            r.RefreshData();
        }
    }

    private void LogoutNav_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDialogWindow.Ask(this, "تأكيد تسجيل الخروج", "هل تريد تسجيل الخروج من النظام؟"))
            return;

        if (AppSession.ActiveShift != null)
        {
            if (ConfirmDialogWindow.Ask(this, "إغلاق الوردية", "لا تزال الوردية الحالية مفتوحة. هل تريد إغلاقها الآن قبل الخروج؟"))
            {
                WindowGuard.ShowSingleModal(this, () => new ShiftDialogWindow(isOpening: false));
            }
        }

        AuditService.Log("تسجيل خروج", "User", AppSession.CurrentUser?.UserId, $"تسجيل خروج {AppSession.CurrentCashierName}");
        _isLoggingOut = true;
        Close();
    }
}
