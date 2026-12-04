using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using RestaurantPOS.Data;
using RestaurantPOS.Services;
using RestaurantPOS.Views;

namespace RestaurantPOS;

public partial class App : Application
{
    private static bool _cultureConfigured;
    private static readonly CultureInfo EnglishCulture = BuildEnglishCulture();

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            AppLogger.LogError("App.DispatcherUnhandledException", args.Exception);
            MessageBox.Show($"حدث خطأ غير متوقع:\n{args.Exception.Message}", "تنبيه النظام",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                AppLogger.LogError("AppDomain.UnhandledException", ex);
                MessageBox.Show($"حدث خطأ عام في النظام:\n{ex.Message}", "تنبيه النظام",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            AppLogger.LogError("TaskScheduler.UnobservedTaskException", args.Exception);
            args.SetObserved();
        };

        ConfigureEnglishDigitsGregorianCulture();
        base.OnStartup(e);

        try
        {
            DatabaseInitializer.Initialize();
            new SettingsService().GetSettings();
        }
        catch (Exception ex)
        {
            AppLogger.LogError("App.OnStartup.DatabaseInit", ex);
            MessageBox.Show($"تعذر تهيئة قاعدة البيانات المحلية:\n{ex.Message}", "خطأ في قاعدة البيانات",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        ShowLoginFlow();
    }

    private static bool _isShowingLogin;

    public static void ShowLoginFlow()
    {
        if (_isShowingLogin) return;
        _isShowingLogin = true;
        try
        {
            if (Current.Windows.OfType<MainWindow>().FirstOrDefault(w => w.IsVisible) is MainWindow existingMain)
            {
                existingMain.Activate();
                return;
            }

            AppSession.Clear();
            Current.MainWindow = null;

            bool? result;
            try
            {
                var login = new LoginWindow();
                ApplyEnglishDigits(login);
                result = login.ShowDialog();
            }
            catch (Exception ex)
            {
                AppLogger.LogError("App.ShowLoginFlow.LoginWindow", ex);
                MessageBox.Show($"حدث خطأ أثناء فتح شاشة تسجيل الدخول:\n{ex.Message}", "تنبيه النظام",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Current.Shutdown();
                return;
            }

            if (result == true && AppSession.CurrentUser != null)
            {
                try
                {
                    var main = new MainWindow();
                    ApplyEnglishDigits(main);
                    Current.MainWindow = main;
                    main.Show();
                    main.WindowState = WindowState.Maximized;
                    main.Topmost = true;
                    main.Activate();
                    main.Topmost = false;
                    main.Focus();
                }
                catch (Exception ex)
                {
                    AppLogger.LogError("App.ShowLoginFlow.MainWindow", ex);
                    AppSession.Clear();
                    MessageBox.Show($"تعذر فتح الشاشة الرئيسية:\n{ex.Message}", "تنبيه النظام",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    Current.Shutdown();
                }
            }
            else
            {
                Current.Shutdown();
            }
        }
        finally
        {
            _isShowingLogin = false;
        }
    }

    public static void ApplyEnglishDigits(DependencyObject target)
    {
        try
        {
            NumberSubstitution.SetSubstitution(target, NumberSubstitutionMethod.European);
            NumberSubstitution.SetCultureSource(target, NumberCultureSource.Override);
            NumberSubstitution.SetCultureOverride(target, EnglishCulture);
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("App.ApplyEnglishDigits", "Could not apply NumberSubstitution on element.", ex);
        }
    }

    private static CultureInfo BuildEnglishCulture()
    {
        var culture = (CultureInfo)new CultureInfo("en-GB", useUserOverride: false).Clone();
        culture.DateTimeFormat.Calendar = new GregorianCalendar();
        culture.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
        culture.DateTimeFormat.LongDatePattern = "dd/MM/yyyy";
        culture.DateTimeFormat.ShortTimePattern = "hh:mm tt";
        culture.DateTimeFormat.LongTimePattern = "hh:mm:ss tt";
        culture.NumberFormat.DigitSubstitution = DigitShapes.None;
        culture.NumberFormat.NativeDigits = new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        culture.NumberFormat.NumberDecimalSeparator = ".";
        culture.NumberFormat.CurrencyDecimalSeparator = ".";
        culture.NumberFormat.NumberGroupSeparator = ",";
        culture.NumberFormat.CurrencyGroupSeparator = ",";
        return culture;
    }

    private static void ConfigureEnglishDigitsGregorianCulture()
    {
        CultureInfo.DefaultThreadCurrentCulture = EnglishCulture;
        CultureInfo.DefaultThreadCurrentUICulture = EnglishCulture;
        Thread.CurrentThread.CurrentCulture = EnglishCulture;
        Thread.CurrentThread.CurrentUICulture = EnglishCulture;

        if (_cultureConfigured) return;
        _cultureConfigured = true;

        try
        {
            var lang = XmlLanguage.GetLanguage("en-GB");
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(lang));
            FrameworkContentElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkContentElement),
                new FrameworkPropertyMetadata(lang));
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("App.ConfigureEnglishDigitsGregorianCulture", "LanguageProperty metadata already configured.", ex);
        }

        EventManager.RegisterClassHandler(
            typeof(Window),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) =>
            {
                if (sender is DependencyObject dobj)
                {
                    ApplyEnglishDigits(dobj);
                }
            }));
    }
}
