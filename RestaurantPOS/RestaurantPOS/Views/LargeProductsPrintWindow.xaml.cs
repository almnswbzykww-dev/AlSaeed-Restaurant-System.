using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class LargeProductsPrintWindow : Window
{
    private readonly List<Product> _products;

    public LargeProductsPrintWindow(List<Product> products)
    {
        InitializeComponent();
        _products = products;
        LargeDocViewer.Document = BuildLargeA4Document(_products);
    }

    private static FlowDocument BuildLargeA4Document(List<Product> products)
    {
        var settings = AppSession.CurrentSettings;
        var inv = CultureInfo.InvariantCulture;

        var headers = new List<string> { "م", "الكود", "اسم الوجبة", "التصنيف", "الوحدة", "السعر", "الحالة" };
        var rows = new List<List<string>>();
        for (int idx = 0; idx < products.Count; idx++)
        {
            var prod = products[idx];
            rows.Add(
            [
                (idx + 1).ToString(inv),
                prod.Code,
                prod.Name,
                prod.CategoryName,
                prod.Unit,
                MediaHelper.FormatAmount(prod.Price, settings.CurrencySymbol),
                prod.IsActive ? "فعال" : "موقوف"
            ]);
        }

        int activeCount = products.Count(p => p.IsActive);
        decimal totalCatalogPrices = products.Sum(p => p.Price);
        string summary =
            $"إجمالي الأصناف: {products.Count.ToString(inv)}   |   " +
            $"الأصناف الفعالة: {activeCount.ToString(inv)}   |   " +
            $"مجموع الأسعار: {MediaHelper.FormatAmount(totalCatalogPrices, settings.CurrencySymbol)}";

        var req = DocumentTemplateService.CreateGeneralReportRequest(
            "قائمة الأصناف والأسعار",
            headers,
            rows,
            summary,
            $"تحديث: {DateTime.Now.ToString("yyyy/MM/dd", inv)}",
            $"CAT-MENU-{DateTime.Now:yyyyMMdd}");

        return DocumentTemplateService.BuildA4Document(req);
    }

    private void PrintLargeButton_Click(object sender, RoutedEventArgs e)
    {
        var res = UniversalPrintHelper.PrintInteractive(
            () => BuildLargeA4Document(_products),
            "طباعة قائمة الأصناف",
            AppSession.CurrentSettings?.PrinterName,
            isThermal: false,
            is58mm: false);

        if (res.Success)
        {
            ToastService.ShowSuccess("تم إرسال قائمة الأصناف إلى الطابعة بنجاح.");
            Close();
        }
        else if (!res.Cancelled)
        {
            ToastService.ShowError(res.Message);
        }
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
