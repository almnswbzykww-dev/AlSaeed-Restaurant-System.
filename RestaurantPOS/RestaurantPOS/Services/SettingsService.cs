using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class SettingsService
{
    public Setting GetSettings()
    {
        using var db = new AppDbContext();
        var s = db.Settings.AsNoTracking().FirstOrDefault() ?? new Setting();
        AppSession.CurrentSettings = s;
        return s;
    }

    public (bool Success, string Message) SaveSettings(Setting updated)
    {
        if (!AppSession.IsAdmin)
            return (false, "تعديل الإعدادات متاح للمدير فقط.");

        using var db = new AppDbContext();
        var entity = db.Settings.FirstOrDefault();
        if (entity == null)
        {
            db.Settings.Add(updated);
        }
        else
        {
            entity.RestaurantName = updated.RestaurantName.Trim();
            entity.Subtitle = updated.Subtitle.Trim();
            entity.LogoPath = updated.LogoPath;
            entity.LogoBase64 = updated.LogoBase64;
            entity.HeroImagePath = updated.HeroImagePath;
            entity.HeroImageBase64 = updated.HeroImageBase64;
            entity.Address = updated.Address.Trim();
            entity.Phone = updated.Phone.Trim();
            entity.ReceiptFooter = updated.ReceiptFooter.Trim();
            entity.CurrencySymbol = string.IsNullOrWhiteSpace(updated.CurrencySymbol) ? string.Empty : updated.CurrencySymbol.Trim();
            entity.TaxEnabled = updated.TaxEnabled;
            entity.DefaultTaxRate = updated.DefaultTaxRate;
            entity.DeliveryFeeEnabled = updated.DeliveryFeeEnabled;
            entity.DefaultDeliveryFee = updated.DefaultDeliveryFee;
            entity.PrinterName = updated.PrinterName;
            entity.PaperWidth = updated.PaperWidth == "58mm" ? "58mm" : "80mm";
            entity.AutoPrintOnSave = updated.AutoPrintOnSave;
            entity.BackupDirectory = updated.BackupDirectory;
            if (updated.CashierPermissions != null)
            {
                entity.CashierPermissions = updated.CashierPermissions;
            }
            entity.DocumentTitle = string.IsNullOrWhiteSpace(updated.DocumentTitle) ? "كشف حساب" : updated.DocumentTitle.Trim();
            entity.DocumentClosingPhrase = updated.DocumentClosingPhrase?.Trim() ?? string.Empty;
            entity.DocumentFooterText = updated.DocumentFooterText?.Trim() ?? string.Empty;
            entity.DocShowLogo = updated.DocShowLogo;
            entity.DocShowPhone = updated.DocShowPhone;
            entity.DocShowAddress = updated.DocShowAddress;
            entity.DocShowNotes = updated.DocShowNotes;
            entity.DocShowSignature = updated.DocShowSignature;
            entity.DocShowQrCode = updated.DocShowQrCode;
            entity.DocShowDocumentNumber = updated.DocShowDocumentNumber;
            entity.DocShowDate = updated.DocShowDate;
            entity.DocShowUsername = updated.DocShowUsername;
            if (updated.DocFieldPreferences != null)
            {
                entity.DocFieldPreferences = updated.DocFieldPreferences;
            }
        }

        db.SaveChanges();
        AppSession.CurrentSettings = db.Settings.AsNoTracking().First();
        AppSession.NotifySettingsChanged();
        AuditService.Log("تحديث الإعدادات", "Setting", entity?.SettingId, "تم تحديث إعدادات المطعم والطابعة");
        return (true, "تم حفظ الإعدادات بنجاح.");
    }

    public (bool Success, string Message) SaveCashierPermissions(IEnumerable<string> allowedRoutes)
    {
        if (!AppSession.IsAdmin)
            return (false, "تعديل صلاحيات الكاشير متاح لمدير النظام فقط.");

        var normalized = string.Join(",",
            allowedRoutes
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim())
                .Distinct(StringComparer.Ordinal));

        using var db = new AppDbContext();
        var entity = db.Settings.FirstOrDefault();
        if (entity == null)
        {
            entity = new Setting { CashierPermissions = normalized };
            db.Settings.Add(entity);
        }
        else
        {
            entity.CashierPermissions = normalized;
        }

        db.SaveChanges();
        AppSession.CurrentSettings = db.Settings.AsNoTracking().First();
        AppSession.NotifySettingsChanged();
        AuditService.Log("تعديل صلاحيات الكاشير", "Setting", entity.SettingId, $"تم تحديث صلاحيات الكاشير: {normalized}");
        return (true, "تم حفظ صلاحيات الكاشير بنجاح.");
    }
}
