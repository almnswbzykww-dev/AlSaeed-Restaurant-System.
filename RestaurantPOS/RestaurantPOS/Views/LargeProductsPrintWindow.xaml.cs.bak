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

        // True A4 page sizing (210mm x 297mm @ 96 DPI = 793.7 x 1122.5)
        var doc = new FlowDocument
        {
            FlowDirection = FlowDirection.RightToLeft,
            PageWidth = 793.7,
            PageHeight = 1122.5,
            ColumnWidth = 720,
            PagePadding = new Thickness(36),
            FontFamily = new FontFamily("Segoe UI, Tahoma"),
            FontSize = 12,
            Background = Brushes.White,
            Foreground = new SolidColorBrush(Color.FromRgb(36, 20, 56))
        };

        var purpleDark = new SolidColorBrush(Color.FromRgb(70, 29, 107));
        var purpleHeaderBg = new SolidColorBrush(Color.FromRgb(91, 44, 131));
        var borderBrush = new SolidColorBrush(Color.FromRgb(199, 185, 220));
        var altRowBg = new SolidColorBrush(Color.FromRgb(250, 247, 254));
        var summaryBg = new SolidColorBrush(Color.FromRgb(243, 236, 249));

        // Optional Logo centered at top
        var logoImg = MediaHelper.LoadSafeImage(settings.LogoPath, MediaHelper.DefaultLogoPath, settings.LogoBase64);
        if (logoImg != null)
        {
            var imgControl = new Image
            {
                Source = logoImg,
                Width = 74,
                Height = 74,
                Stretch = Stretch.UniformToFill
            };
            var logoPara = new Paragraph(new InlineUIContainer(imgControl))
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };
            doc.Blocks.Add(logoPara);
        }

        // Large Restaurant Title
        doc.Blocks.Add(new Paragraph(new Run(string.IsNullOrWhiteSpace(settings.RestaurantName) ? "مطعم السعيد" : settings.RestaurantName))
        {
            FontSize = 24,
            FontWeight = FontWeights.Black,
            Foreground = purpleDark,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 2)
        });

        doc.Blocks.Add(new Paragraph(new Run("قائمة الأصناف والأسعار"))
        {
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(59, 42, 82)),
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 6)
        });

        var metaParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(settings.Address)) metaParts.Add($"العنوان: {settings.Address}");
        if (!string.IsNullOrWhiteSpace(settings.Phone)) metaParts.Add($"الهاتف: {settings.Phone}");
        metaParts.Add($"التاريخ: {DateTime.Now.ToString("dd/MM/yyyy", inv)}");
        metaParts.Add($"الوقت: {DateTime.Now.ToString("HH:mm:ss", inv)}");

        doc.Blocks.Add(new Paragraph(new Run(string.Join("   |   ", metaParts)))
        {
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(101, 87, 122)),
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8)
        });

        doc.Blocks.Add(new BlockUIContainer(new System.Windows.Controls.Border
        {
            Height = 3,
            Background = new SolidColorBrush(Color.FromRgb(242, 201, 76)),
            Margin = new Thickness(0, 0, 0, 12)
        }));

        // Full-Width A4 Products Table
        var table = new Table
        {
            CellSpacing = 0,
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1)
        };

        table.Columns.Add(new TableColumn { Width = new GridLength(44) });   // م
        table.Columns.Add(new TableColumn { Width = new GridLength(95) });   // الكود
        table.Columns.Add(new TableColumn { Width = new GridLength(215) });  // اسم الوجبة
        table.Columns.Add(new TableColumn { Width = new GridLength(110) });  // التصنيف
        table.Columns.Add(new TableColumn { Width = new GridLength(80) });   // الوحدة
        table.Columns.Add(new TableColumn { Width = new GridLength(105) });  // السعر
        table.Columns.Add(new TableColumn { Width = new GridLength(70) });   // الحالة

        var headerRow = new TableRow { Background = purpleHeaderBg };
        var headers = new[] { "م", "الكود", "اسم الوجبة", "التصنيف", "الوحدة", "السعر", "الحالة" };
        for (int i = 0; i < headers.Length; i++)
        {
            var p = new Paragraph(new Run(headers[i]))
            {
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = Brushes.White,
                TextAlignment = i == 2 ? TextAlignment.Right : TextAlignment.Center,
                Margin = new Thickness(6, 8, 6, 8)
            };
            headerRow.Cells.Add(new TableCell(p)
            {
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(0, 0, 0.5, 1)
            });
        }

        var headerGroup = new TableRowGroup();
        headerGroup.Rows.Add(headerRow);
        table.RowGroups.Add(headerGroup);

        var bodyGroup = new TableRowGroup();
        for (int idx = 0; idx < products.Count; idx++)
        {
            var prod = products[idx];
            var row = new TableRow
            {
                Background = idx % 2 == 0 ? Brushes.White : altRowBg
            };

            string[] vals =
            [
                (idx + 1).ToString(inv),
                prod.Code,
                prod.Name,
                prod.CategoryName,
                prod.Unit,
                MediaHelper.FormatAmount(prod.Price, settings.CurrencySymbol),
                prod.IsActive ? "فعال" : "موقوف"
            ];

            for (int col = 0; col < vals.Length; col++)
            {
                var cellPara = new Paragraph(new Run(vals[col]))
                {
                    FontSize = 11.5,
                    FontWeight = (col == 2 || col == 5) ? FontWeights.Bold : FontWeights.Normal,
                    TextAlignment = col == 2 ? TextAlignment.Right : TextAlignment.Center,
                    Margin = new Thickness(6, 6, 6, 6)
                };
                row.Cells.Add(new TableCell(cellPara)
                {
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(0, 0, 0.5, 0.6)
                });
            }

            bodyGroup.Rows.Add(row);
        }

        table.RowGroups.Add(bodyGroup);
        doc.Blocks.Add(table);

        // Large Summary Banner at Bottom of Sheet
        int activeCount = products.Count(p => p.IsActive);
        decimal totalCatalogPrices = products.Sum(p => p.Price);

        var summaryTable = new Table
        {
            CellSpacing = 0,
            Margin = new Thickness(0, 14, 0, 0),
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(1)
        };
        summaryTable.Columns.Add(new TableColumn { Width = new GridLength(240) });
        summaryTable.Columns.Add(new TableColumn { Width = new GridLength(240) });
        summaryTable.Columns.Add(new TableColumn { Width = new GridLength(240) });

        var sumRow = new TableRow { Background = summaryBg };
        sumRow.Cells.Add(new TableCell(new Paragraph(new Run($"إجمالي عدد الأصناف: {products.Count.ToString(inv)}"))
        {
            FontWeight = FontWeights.Bold,
            FontSize = 12,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(8)
        }));
        sumRow.Cells.Add(new TableCell(new Paragraph(new Run($"الأصناف الفعالة: {activeCount.ToString(inv)}"))
        {
            FontWeight = FontWeights.Bold,
            FontSize = 12,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(8)
        }));
        sumRow.Cells.Add(new TableCell(new Paragraph(new Run($"مجموع الأسعار: {MediaHelper.FormatAmount(totalCatalogPrices, settings.CurrencySymbol)}"))
        {
            FontWeight = FontWeights.Bold,
            FontSize = 12,
            Foreground = purpleDark,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(8)
        }));

        var sumGroup = new TableRowGroup();
        sumGroup.Rows.Add(sumRow);
        summaryTable.RowGroups.Add(sumGroup);
        doc.Blocks.Add(summaryTable);

        var footerText = string.IsNullOrWhiteSpace(settings.ReceiptFooter) ? "شكرًا لزيارتكم" : settings.ReceiptFooter;
        doc.Blocks.Add(new Paragraph(new Run($"{settings.RestaurantName} — {footerText}"))
        {
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(101, 87, 122)),
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 18, 0, 0)
        });

        return doc;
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
