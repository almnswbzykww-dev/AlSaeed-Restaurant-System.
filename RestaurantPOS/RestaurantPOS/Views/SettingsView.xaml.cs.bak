using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;
using RestaurantPOS.ViewModels;

namespace RestaurantPOS.Views;

public partial class SettingsView : UserControl, IRefreshableView
{
    private readonly SettingsService _settingsService = new();
    private readonly BackupService _backupService = new();
    private readonly AuthService _authService = new();
    private readonly ThermalReceiptService _receiptService = new();
    private string? _logoBase64;
    private string? _heroImageBase64;
    private bool _isLoading = true;

    public SettingsView()
    {
        _isLoading = true;
        InitializeComponent();
        RefreshData();
        _isLoading = false;
    }

    public void RefreshData()
    {
        ApplyRoleTabs();
        LoadSettings();
    }

    private void ApplyRoleTabs()
    {
        bool isAdmin = AppSession.IsAdmin;
        SaveSettingsHeaderBtn.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        RestaurantInfoTab.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        InvoicesPrintTab.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        BackupTab.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        ChangePasswordTab.Visibility = Visibility.Visible;
        ChangePasswordTab.Header = isAdmin ? "مدير النظام وصلاحيات الكاشير" : "تغيير كلمة المرور";
        PasswordCardTitleText.Text = isAdmin ? "بيانات مدير النظام وكلمة المرور" : "تغيير كلمة المرور للحساب الحالي";
        ChangePasswordSubmitBtn.Content = isAdmin ? "حفظ بيانات مدير النظام" : "تحديث كلمة المرور";
        AdminAccountFields.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        CashierPermissionsCard.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;

        if (!isAdmin)
        {
            SettingsTabs.SelectedItem = ChangePasswordTab;
        }
        else if (SettingsTabs.SelectedItem == null)
        {
            SettingsTabs.SelectedItem = RestaurantInfoTab;
        }
    }

    private void LoadSettings()
    {
        _isLoading = true;
        try
        {
            var s = _settingsService.GetSettings();
            RestaurantNameBox.Text = s.RestaurantName;
            SubtitleBox.Text = s.Subtitle;
            AddressBox.Text = s.Address;
            PhoneBox.Text = s.Phone;
            FooterBox.Text = s.ReceiptFooter;
            CurrencyBox.Text = s.CurrencySymbol;
            LogoPathBox.Text = s.LogoPath ?? string.Empty;
            HeroPathBox.Text = s.HeroImagePath ?? string.Empty;
            _logoBase64 = s.LogoBase64;
            _heroImageBase64 = s.HeroImageBase64;

            LogoPreviewImage.Source = MediaHelper.LoadSafeImage(s.LogoPath, MediaHelper.DefaultLogoPath, s.LogoBase64);
            HeroPreviewImage.Source = MediaHelper.LoadSafeImage(s.HeroImagePath, MediaHelper.DefaultHeroPath, s.HeroImageBase64);

            TaxEnabledCheck.IsChecked = s.TaxEnabled;
            TaxRateBox.Text = s.DefaultTaxRate.ToString("0.##");
            DeliveryEnabledCheck.IsChecked = s.DeliveryFeeEnabled;
            DeliveryFeeBox.Text = s.DefaultDeliveryFee.ToString("0.##");

            RefreshPrintersList(s.PrinterName);

            PaperWidthCombo.SelectedIndex = s.PaperWidth == "58mm" ? 1 : 0;
            AutoPrintCheck.IsChecked = s.AutoPrintOnSave;

            if (AppSession.IsAdmin)
            {
                var primaryAdmin = _authService.GetPrimaryAdmin();
                if (primaryAdmin != null)
                {
                    AdminUsernameBox.Text = primaryAdmin.Username;
                    AdminDisplayNameBox.Text = primaryAdmin.DisplayName;
                }

                var allowedRoutes = AppSession.GetAllowedCashierRoutes();
                foreach (var cb in CashierPermissionsGrid.Children.OfType<CheckBox>())
                {
                    var route = cb.Tag?.ToString() ?? string.Empty;
                    cb.IsChecked = allowedRoutes.Contains(route);
                }
            }
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void RefreshPrintersList(string? preferredName = null)
    {
        var printers = ThermalReceiptService.GetInstalledPrinters();
        var defaultPrinter = UniversalPrintHelper.GetDefaultPrinterName();
        PrinterCombo.ItemsSource = printers;

        if (!string.IsNullOrWhiteSpace(preferredName))
            PrinterCombo.Text = preferredName;
        else if (!string.IsNullOrWhiteSpace(defaultPrinter) && string.IsNullOrWhiteSpace(PrinterCombo.Text))
            PrinterCombo.Text = defaultPrinter;

        if (printers.Count == 0)
        {
            PrinterStatusText.Text = UniversalPrintHelper.NoPrinterMessage;
            PrinterStatusText.Foreground = TryFindResource("DangerBrush") as System.Windows.Media.Brush
                ?? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(198, 40, 56));
        }
        else
        {
            var defLabel = string.IsNullOrWhiteSpace(defaultPrinter) ? "غير محددة" : defaultPrinter;
            PrinterStatusText.Text = $"تم اكتشاف {printers.Count} طابعة متصلة. الطابعة الافتراضية للنظام: {defLabel}";
            PrinterStatusText.Foreground = TryFindResource("SuccessBrush") as System.Windows.Media.Brush
                ?? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(27, 122, 67));
        }
    }

    private Setting BuildUpdatedSettingsFromUi()
    {
        MediaHelper.TryParseDecimal(TaxRateBox.Text, out var taxRate);
        MediaHelper.TryParseDecimal(DeliveryFeeBox.Text, out var deliveryFee);

        return new Setting
        {
            RestaurantName = string.IsNullOrWhiteSpace(RestaurantNameBox.Text) ? "مطعم السعيد" : RestaurantNameBox.Text,
            Subtitle = SubtitleBox.Text,
            Address = AddressBox.Text,
            Phone = PhoneBox.Text,
            ReceiptFooter = FooterBox.Text,
            CurrencySymbol = string.IsNullOrWhiteSpace(CurrencyBox.Text) ? string.Empty : CurrencyBox.Text.Trim(),
            LogoPath = string.IsNullOrWhiteSpace(LogoPathBox.Text) ? null : LogoPathBox.Text,
            LogoBase64 = _logoBase64,
            HeroImagePath = string.IsNullOrWhiteSpace(HeroPathBox.Text) ? null : HeroPathBox.Text,
            HeroImageBase64 = _heroImageBase64,
            TaxEnabled = TaxEnabledCheck.IsChecked == true,
            DefaultTaxRate = Math.Max(0m, taxRate),
            DeliveryFeeEnabled = DeliveryEnabledCheck.IsChecked == true,
            DefaultDeliveryFee = Math.Max(0m, deliveryFee),
            PrinterName = string.IsNullOrWhiteSpace(PrinterCombo.Text) ? null : PrinterCombo.Text.Trim(),
            PaperWidth = PaperWidthCombo.SelectedIndex == 1 ? "58mm" : "80mm",
            AutoPrintOnSave = AutoPrintCheck.IsChecked == true,
            CashierPermissions = AppSession.CurrentSettings.CashierPermissions
        };
    }

    private void ApplyLiveAcrossSystem(bool persistToDb)
    {
        if (_isLoading) return;
        var updated = BuildUpdatedSettingsFromUi();
        if (persistToDb && AppSession.IsAdmin)
        {
            _settingsService.SaveSettings(updated);
        }
        else
        {
            AppSession.CurrentSettings = updated;
            AppSession.NotifySettingsChanged();
        }
    }

    private void SettingField_Changed(object sender, TextChangedEventArgs e) => ApplyLiveAcrossSystem(persistToDb: true);

    private void SettingCheck_Changed(object sender, RoutedEventArgs e) => ApplyLiveAcrossSystem(persistToDb: true);

    private void SettingCombo_Changed(object sender, SelectionChangedEventArgs e) => ApplyLiveAcrossSystem(persistToDb: true);

    private void BrowseLogoBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "ملفات الصور|*.jpg;*.jpeg;*.png;*.bmp", Title = "اختر شعار المطعم" };
        if (dlg.ShowDialog() == true)
        {
            var copied = MediaHelper.CopyImageToMedia(dlg.FileName, "logo");
            if (copied != null)
            {
                LogoPathBox.Text = copied;
                _logoBase64 = MediaHelper.FileToBase64(copied);
                LogoPreviewImage.Source = MediaHelper.LoadSafeImage(copied, MediaHelper.DefaultLogoPath, _logoBase64);
                ApplyLiveAcrossSystem(persistToDb: true);
                ToastService.ShowSuccess("تم تغيير الشعار وحفظه في قاعدة البيانات وتطبيقه تلقائيًا على النظام.");
            }
        }
    }

    private void BrowseHeroBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "ملفات الصور|*.jpg;*.jpeg;*.png;*.bmp", Title = "اختر صورة خلفية المطعم" };
        if (dlg.ShowDialog() == true)
        {
            var copied = MediaHelper.CopyImageToMedia(dlg.FileName, "hero");
            if (copied != null)
            {
                HeroPathBox.Text = copied;
                _heroImageBase64 = MediaHelper.FileToBase64(copied);
                HeroPreviewImage.Source = MediaHelper.LoadSafeImage(copied, MediaHelper.DefaultHeroPath, _heroImageBase64);
                ApplyLiveAcrossSystem(persistToDb: true);
                ToastService.ShowSuccess("تم تغيير صورة الخلفية وحفظها في قاعدة البيانات وتطبيقها تلقائيًا على النظام.");
            }
        }
    }

    private void SaveSettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        var res = _settingsService.SaveSettings(BuildUpdatedSettingsFromUi());
        if (res.Success)
            ToastService.ShowSuccess("تم حفظ الإعدادات وتطبيقها تلقائيًا على كامل النظام.");
        else
            ToastService.ShowWarning(res.Message);
    }

    private void ScanPrintersBtn_Click(object sender, RoutedEventArgs e)
    {
        RefreshPrintersList(PrinterCombo.Text);
        var count = (PrinterCombo.ItemsSource as IEnumerable<string>)?.Count() ?? 0;
        if (count == 0)
            ToastService.ShowWarning(UniversalPrintHelper.NoPrinterMessage);
        else
            ToastService.ShowSuccess($"تم العثور على {count} طابعة جاهزة للاستخدام.");
    }

    private void SetDefaultPrinterBtn_Click(object sender, RoutedEventArgs e)
    {
        var chosen = PrinterCombo.Text?.Trim();
        if (string.IsNullOrWhiteSpace(chosen))
        {
            ToastService.ShowWarning("اختر طابعة من القائمة أولاً أو ابحث عن الطابعات المتصلة.");
            return;
        }

        UniversalPrintHelper.TrySetWindowsDefaultPrinter(chosen);
        var updated = BuildUpdatedSettingsFromUi();
        updated.PrinterName = chosen;
        var res = _settingsService.SaveSettings(updated);
        RefreshPrintersList(chosen);
        if (res.Success)
            ToastService.ShowSuccess($"تم تعيين «{chosen}» كطابعة افتراضية للنظام بنجاح.");
        else
            ToastService.ShowWarning(res.Message);
    }

    private void TestPrintBtn_Click(object sender, RoutedEventArgs e)
    {
        var settings = BuildUpdatedSettingsFromUi();
        if (!UniversalPrintHelper.HasInstalledPrinters())
        {
            ToastService.ShowWarning(UniversalPrintHelper.NoPrinterMessage);
            ConfirmDialogWindow.Alert(Window.GetWindow(this), "تنبيه الطابعة", UniversalPrintHelper.NoPrinterMessage);
            return;
        }

        var res = _receiptService.PrintTestReceipt(settings);
        if (res.Success)
            ToastService.ShowSuccess(res.Message);
        else
            ToastService.ShowWarning(res.Message);
    }

    private void BackupPdfBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"AlSaeedPOS_Backup_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };
        if (dlg.ShowDialog() != true) return;
        var res = _backupService.CreatePdfBackup(dlg.FileName);
        if (res.Success)
            ToastService.ShowSuccess(res.Message);
        else
            ToastService.ShowError(res.Message);
    }

    private void BackupBtn_Click(object sender, RoutedEventArgs e)
    {
        var res = _backupService.CreateBackup();
        if (res.Success)
            ToastService.ShowSuccess(res.Message);
        else
            ToastService.ShowError(res.Message);
    }

    private void BackupCustomBtn_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "SQLite Database (*.db)|*.db",
            FileName = $"AlSaeedPOS_Backup_{DateTime.Now:yyyyMMdd_HHmm}.db"
        };
        if (dlg.ShowDialog() != true) return;
        var res = _backupService.CreateBackup(dlg.FileName);
        if (res.Success)
            ToastService.ShowSuccess(res.Message);
        else
            ToastService.ShowError(res.Message);
    }

    private void RestoreBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), "تأكيد استعادة النسخة الاحتياطية",
            "تحذير: استعادة نسخة احتياطية ستستبدل جميع البيانات الحالية بالنسخة المختارة. هل أنت متأكد من المتابعة؟"))
            return;

        var dlg = new OpenFileDialog
        {
            Filter = "SQLite Database (*.db)|*.db",
            Title = "اختر ملف النسخة الاحتياطية"
        };
        if (dlg.ShowDialog() != true) return;

        var res = _backupService.RestoreBackup(dlg.FileName);
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            LoadSettings();
            AppSession.NotifySettingsChanged();
        }
        else
        {
            ToastService.ShowError(res.Message);
        }
    }

    private void ClearAllDataBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdmin)
        {
            ToastService.ShowError("هذه العملية متاحة لمدير النظام فقط.");
            return;
        }

        if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), "تأكيد مسح كل البيانات",
            "هل تريد مسح كل البيانات المضافة مسبقاً (الأصناف، الفواتير، المشتريات، المصروفات، العملاء، الموردون، والمخزون) للبدء بإدخال بيانات جديدة؟"))
            return;

        if (!ConfirmDialogWindow.Ask(Window.GetWindow(this), "تأكيد نهائي",
            "سيتم تصفير جميع السجلات نهائياً مع الاحتفاظ بحسابات المستخدمين وإعدادات المطعم. هل أنت متأكد؟"))
            return;

        var res = _backupService.ClearAllAddedData();
        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            if (Window.GetWindow(this) is MainWindow mainWin)
            {
                mainWin.ResetAfterDataClear();
            }
        }
        else
        {
            ToastService.ShowError(res.Message);
        }
    }

    private void ChangePasswordBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(NewPassBox.Password) || !string.IsNullOrEmpty(ConfirmPassBox.Password))
        {
            if (NewPassBox.Password != ConfirmPassBox.Password)
            {
                ToastService.ShowWarning("كلمة المرور الجديدة وتأكيدها غير متطابقين.");
                return;
            }
        }

        var res = AppSession.IsAdmin
            ? _authService.UpdateAdminAccount(AdminUsernameBox.Text, AdminDisplayNameBox.Text, CurrentPassBox.Password, NewPassBox.Password)
            : _authService.ChangeOwnPassword(CurrentPassBox.Password, NewPassBox.Password);

        if (res.Success)
        {
            ToastService.ShowSuccess(res.Message);
            CurrentPassBox.Clear();
            NewPassBox.Clear();
            ConfirmPassBox.Clear();
        }
        else
        {
            ToastService.ShowWarning(res.Message);
        }
    }

    private void SelectAllPermsBtn_Click(object sender, RoutedEventArgs e)
    {
        foreach (var cb in CashierPermissionsGrid.Children.OfType<CheckBox>())
        {
            cb.IsChecked = true;
        }
    }

    private void ResetDefaultPermsBtn_Click(object sender, RoutedEventArgs e)
    {
        var defaults = AppSession.DefaultCashierRoutes
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var cb in CashierPermissionsGrid.Children.OfType<CheckBox>())
        {
            var route = cb.Tag?.ToString() ?? string.Empty;
            cb.IsChecked = defaults.Contains(route);
        }
    }

    private void SavePermissionsBtn_Click(object sender, RoutedEventArgs e)
    {
        var selected = CashierPermissionsGrid.Children
            .OfType<CheckBox>()
            .Where(cb => cb.IsChecked == true)
            .Select(cb => cb.Tag?.ToString() ?? string.Empty)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .ToList();

        var res = _settingsService.SaveCashierPermissions(selected);
        if (res.Success)
            ToastService.ShowSuccess(res.Message);
        else
            ToastService.ShowWarning(res.Message);
    }
}
