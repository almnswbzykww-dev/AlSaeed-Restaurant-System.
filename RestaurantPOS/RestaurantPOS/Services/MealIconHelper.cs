using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;

namespace RestaurantPOS.Services;

public record MealIconMeta(
    string Key,
    string Label,
    string GeometryKey,
    string FallbackPathData,
    string ColorHex,
    string BgHex,
    string BorderHex);

public static class MealIconHelper
{
    public static readonly IReadOnlyList<MealIconMeta> Options = new List<MealIconMeta>
    {
        new("rice", "أرز / مندي", "MealIconRice",
            "M4,13H20C20,17.2 16.5,20 12,20C7.5,20 4,17.2 4,13ZM5,12C5,9.2 8.1,7.2 12,7.2C15.9,7.2 19,9.2 19,12H5Z",
            "#D97706", "#FFFBEB", "#FDE68A"),
        new("chicken", "دجاج", "MealIconChicken",
            "M14.8,4.2C17.4,4.2 19.5,6.3 19.5,8.9C19.5,11.4 17.7,13.5 15.2,14.4L10.4,16.3L7.7,13.6L9.6,8.8C10.5,6.2 12.5,4.2 14.8,4.2Z",
            "#EA580C", "#FFF7ED", "#FED7AA"),
        new("meat", "لحم", "MealIconMeat",
            "M4.5,11.5C4.5,7.4 8.3,5 12.8,5C16.9,5 20,7.1 20,10.7C20,14.9 16.4,18.5 11.4,18.5C7.1,18.5 4.5,15.7 4.5,11.5Z",
            "#DC2626", "#FEF2F2", "#FECACA"),
        new("saltah", "سلتة / فحسة", "MealIconSaltah",
            "M3.5,10H20.5V12H19.5V12.8C19.5,17 16.2,20 12,20C7.8,20 4.5,17 4.5,12.8V12H3.5V10Z",
            "#C2410C", "#FFF7ED", "#FDBA74"),
        new("fish", "سمك", "MealIconFish",
            "M3.5,12C6.4,7.5 11.3,6.5 15.8,9.2L20,6.7V17.3L15.8,14.8C11.3,17.5 6.4,16.5 3.5,12Z",
            "#0284C7", "#F0F9FF", "#BAE6FD"),
        new("drink", "مشروبات", "MealIconDrink",
            "M13.6,2.8H17.5V4.4H14.8L13.5,8H18.5V9.6H17.3L16.1,20.2H7.9L6.7,9.6H5.5V8H11.8L13.6,2.8Z",
            "#0D9488", "#F0FDFA", "#99F6E4"),
        new("burger", "برجر", "MealIconBurger",
            "M4.5,10.5C4.5,6.8 7.8,4.6 12,4.6C16.2,4.6 19.5,6.8 19.5,10.5H4.5ZM4,11.8H20V14.2H4V11.8ZM4.5,15.6H19.5V18.8H4.5V15.6Z",
            "#D97706", "#FFFBEB", "#FDE68A"),
        new("pizza", "بيتزا", "MealIconPizza",
            "M4,6.4C9.2,4.1 14.8,4.1 20,6.4L12,20.5L4,6.4Z",
            "#EF4444", "#FEF2F2", "#FECACA"),
        new("sandwich", "ساندوتشات", "MealIconSandwich",
            "M4,11L12,4.8L20,11H4ZM4.5,12.2H19.5V14.2H4.5V12.2ZM4,15.4H20V18.6H4V15.4Z",
            "#16A34A", "#F0FDF4", "#BBF7D0"),
        new("dessert", "حلويات", "MealIconDessert",
            "M5,11L13,6L19,11V19H5V11Z",
            "#9333EA", "#FAF5FF", "#E9D5FF"),
        new("sides", "بطاطس / إضافات", "MealIconSides",
            "M6.8,4.5H17.5V10.5H18.2L16.5,20H7.5L5.8,10.5H6.8V4.5Z",
            "#CA8A04", "#FEFCE8", "#FEF08A"),
        new("plate", "وجبة عامة", "MealIconPlate",
            "M4.2,12.6C4.4,8.7 7.8,5.6 12,5.6C16.2,5.6 19.6,8.7 19.8,12.6H4.2ZM3,14H21V15.8H3V14Z",
            "#7C3AED", "#F5F3FF", "#DDD6FE")
    };

    private static readonly Dictionary<string, MealIconMeta> MetaMap = Options.ToDictionary(o => o.Key, o => o);
    private static readonly ConcurrentDictionary<string, Brush> BrushCache = new();
    private static readonly ConcurrentDictionary<string, Geometry> FallbackGeometryCache = new();

    public static string ResolveIconKey(string? name, string? category = null, string? explicitKey = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitKey) && MetaMap.ContainsKey(explicitKey.Trim()))
        {
            return explicitKey.Trim();
        }

        var text = $"{name ?? string.Empty} {category ?? string.Empty}".Trim().ToLowerInvariant();

        if (ContainsAny(text, "سلتة", "سلته", "فحسة", "فحسه", "عصيد", "مرق", "شوربة", "شوربه", "طاجن", "إيدام", "ايدام", "فاصولي", "فول", "ملوخي", "بامية", "باميه", "كبدة", "كبده", "شكشوك"))
            return "saltah";
        if (ContainsAny(text, "سمك", "صيادية", "صياديه", "بحري", "جمبري", "روبيان", "تونة", "تونه", "فيليه", "كنعد", "هامور"))
            return "fish";
        if (ContainsAny(text, "برجر", "برغر", "همبرجر", "تشيز"))
            return "burger";
        if (ContainsAny(text, "بيتزا", "بيزا"))
            return "pizza";
        if (ContainsAny(text, "ساندوتش", "شاورما", "فطيرة", "فطيره", "فطائر", "رول", "تورتيلا", "مطبق"))
            return "sandwich";
        if (ContainsAny(text, "دجاج", "فروج", "شواية", "شوايه", "بروست", "بروستد", "زنجر", "مسحب", "كودو"))
            return "chicken";
        if (ContainsAny(text, "رز", "أرز", "ارز", "مندي", "مضبي", "مظبي", "كبسة", "كبسه", "برياني", "زربيان", "كابلي", "بخاري"))
            return "rice";
        if (ContainsAny(text, "لحم", "لحوم", "حنيذ", "مقلقل", "ستيك", "كباب", "مشوي", "مشاوي", "غنم", "تيس", "عجل", "كفتة", "كفته", "أوصال", "اوصال"))
            return "meat";
        if (ContainsAny(text, "مشروب", "عصير", "بيبسي", "كولا", "سفن", "ماء", "مياه", "شاي", "قهوة", "قهوه", "موهيتو", "لبن", "حليب", "نسكاف", "كابتشينو", "صودا", "بارد"))
            return "drink";
        if (ContainsAny(text, "كنافة", "كنافه", "حلو", "حلى", "حلا", "بسبوس", "كيك", "عريكة", "عريكه", "معصوب", "بقلاو", "آيس", "ايسكريم", "دونات", "قطايف"))
            return "dessert";
        if (ContainsAny(text, "بطاط", "بطاطس", "مقبلات", "سلطة", "سلطه", "إضافات", "اضافات", "خبز", "تميس", "ملوح", "رغيف", "ثوم", "صوص", "حمص", "متبل", "سمبوس"))
            return "sides";

        return "plate";
    }

    private static bool ContainsAny(string text, params string[] keywords)
    {
        foreach (var kw in keywords)
        {
            if (text.Contains(kw, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static MealIconMeta GetMeta(string? iconKey)
    {
        if (!string.IsNullOrWhiteSpace(iconKey) && MetaMap.TryGetValue(iconKey.Trim(), out var meta))
            return meta;
        return MetaMap["plate"];
    }

    public static Geometry GetGeometry(string? name, string? category = null, string? explicitKey = null)
    {
        var meta = GetMeta(ResolveIconKey(name, category, explicitKey));
        if (Application.Current?.TryFindResource(meta.GeometryKey) is Geometry resourceGeo)
            return resourceGeo;

        return FallbackGeometryCache.GetOrAdd(meta.Key, _ =>
        {
            var geo = Geometry.Parse(meta.FallbackPathData);
            if (geo.CanFreeze) geo.Freeze();
            return geo;
        });
    }

    public static Brush GetForegroundBrush(string? name, string? category = null, string? explicitKey = null)
    {
        var meta = GetMeta(ResolveIconKey(name, category, explicitKey));
        return GetFrozenBrush(meta.ColorHex);
    }

    public static Brush GetBackgroundBrush(string? name, string? category = null, string? explicitKey = null)
    {
        var meta = GetMeta(ResolveIconKey(name, category, explicitKey));
        return GetFrozenBrush(meta.BgHex);
    }

    public static Brush GetBorderBrush(string? name, string? category = null, string? explicitKey = null)
    {
        var meta = GetMeta(ResolveIconKey(name, category, explicitKey));
        return GetFrozenBrush(meta.BorderHex);
    }

    private static Brush GetFrozenBrush(string hex)
    {
        return BrushCache.GetOrAdd(hex, h =>
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(h));
            if (brush.CanFreeze) brush.Freeze();
            return brush;
        });
    }
}
