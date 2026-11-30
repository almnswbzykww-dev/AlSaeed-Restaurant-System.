using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public static class AppSession
{
    public static User? CurrentUser { get; set; }
    public static CashierShift? ActiveShift { get; set; }
    public static Setting CurrentSettings { get; set; } = new();

    public const string DefaultCashierRoutes = "Dashboard,Cashier,Invoices,Customers,Shifts,Users,Settings";

    public static readonly string[] AllNavigationRoutes =
    {
        "Dashboard", "Cashier", "Products", "Sales", "Reports", "Settings",
        "Invoices", "Categories", "Expenses", "Purchases", "Inventory",
        "Customers", "Suppliers", "Shifts", "Users"
    };

    public static bool IsAdmin => CurrentUser?.Role == UserRole.Admin;
    public static bool IsCashier => CurrentUser?.Role == UserRole.Cashier;
    public static string CurrentCashierName => CurrentUser?.DisplayName ?? "كاشير";

    public static HashSet<string> GetAllowedCashierRoutes()
    {
        var raw = CurrentSettings?.CashierPermissions ?? DefaultCashierRoutes;
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.Ordinal);
    }

    public static bool CanAccessRoute(string route)
    {
        if (IsAdmin) return true;
        return GetAllowedCashierRoutes().Contains(route);
    }

    public static string GetDefaultStartRoute()
    {
        if (IsAdmin || CanAccessRoute("Cashier")) return "Cashier";
        foreach (var route in AllNavigationRoutes)
        {
            if (CanAccessRoute(route))
                return route;
        }
        return "Settings";
    }

    public static event Action? SettingsChanged;
    public static event Action? ShiftChanged;

    public static void NotifySettingsChanged() => SettingsChanged?.Invoke();
    public static void NotifyShiftChanged() => ShiftChanged?.Invoke();

    public static void Clear()
    {
        CurrentUser = null;
        ActiveShift = null;
    }
}

public static class MediaHelper
{
    public static string AppDataRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SaeedRestaurant");

    public static string MediaFolder => Path.Combine(AppDataRoot, "Media");
    public static string DefaultHeroPath => "pack://application:,,,/Assets/default_hero.jpg";
    public static string DefaultLogoPath => "pack://application:,,,/Assets/default_logo.jpg";

    public static string? CopyImageToMedia(string sourceFilePath, string prefix)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
            return null;

        if (!Directory.Exists(MediaFolder))
            Directory.CreateDirectory(MediaFolder);

        var ext = Path.GetExtension(sourceFilePath);
        var fileName = $"{prefix}_{DateTime.Now:yyyyMMddHHmmssfff}{ext}";
        var destPath = Path.Combine(MediaFolder, fileName);
        File.Copy(sourceFilePath, destPath, true);
        return destPath;
    }

    public static string? FileToBase64(string sourceFilePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
                return null;
            var bytes = File.ReadAllBytes(sourceFilePath);
            return Convert.ToBase64String(bytes);
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("MediaHelper.FileToBase64", $"Could not read file '{sourceFilePath}'", ex);
            return null;
        }
    }

    public static ImageSource? LoadSafeImage(string? customPath, string fallbackPath, string? base64Data = null)
    {
        if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(customPath, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning("MediaHelper.LoadSafeImage.CustomPath", $"Failed to load '{customPath}'", ex);
            }
        }

        if (!string.IsNullOrWhiteSpace(base64Data))
        {
            try
            {
                var bytes = Convert.FromBase64String(base64Data);
                using var ms = new MemoryStream(bytes);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = ms;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning("MediaHelper.LoadSafeImage.Base64", "Failed to decode Base64 image.", ex);
            }
        }

        if (string.IsNullOrWhiteSpace(fallbackPath)) return null;

        bool isPackUri = fallbackPath.StartsWith("pack://", StringComparison.OrdinalIgnoreCase);
        if (!isPackUri && !File.Exists(fallbackPath))
            return null;

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(fallbackPath, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("MediaHelper.LoadSafeImage.Fallback", $"Failed to load fallback '{fallbackPath}'", ex);
            return null;
        }
    }

    public static string NormalizeDigits(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        return input
            .Replace('٠', '0').Replace('١', '1').Replace('٢', '2')
            .Replace('٣', '3').Replace('٤', '4').Replace('٥', '5')
            .Replace('٦', '6').Replace('٧', '7').Replace('٨', '8')
            .Replace('٩', '9')
            .Replace('٫', '.');
    }

    public static bool TryParseDecimal(string? input, out decimal value)
    {
        var normalized = NormalizeDigits(input).Replace('٬', '.').Replace(',', '.').Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            value = 0m;
            return false;
        }
        return decimal.TryParse(
            normalized,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out value);
    }

    public static string FormatAmount(decimal amount, string? currencySymbol = null)
    {
        var num = amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        var cur = (currencySymbol ?? AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty).Trim();
        return string.IsNullOrEmpty(cur) ? num : $"{num} {cur}";
    }
}
