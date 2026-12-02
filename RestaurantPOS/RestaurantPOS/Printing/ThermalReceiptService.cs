using System.Globalization;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RestaurantPOS.Models;
using RestaurantPOS.Services;
using RestaurantPOS.Views;

namespace RestaurantPOS.Printing;

public class ThermalReceiptService
{
    public FlowDocument BuildThermalReceiptDocument(Invoice invoice, Setting settings, string copyLabel = "نسخة العميل")
    {
        bool is58 = string.Equals(settings.PaperWidth, "58mm", StringComparison.OrdinalIgnoreCase);
        var doc = CreateBaseDocument(is58);
        AppendReceiptCopy(doc, invoice, settings, copyLabel, is58);
        return doc;
    }

    public FlowDocument BuildDualCopyPreviewDocument(Invoice invoice, Setting settings)
    {
        bool is58 = string.Equals(settings.PaperWidth, "58mm", StringComparison.OrdinalIgnoreCase);
        var doc = CreateBaseDocument(is58);

        AppendReceiptCopy(doc, invoice, settings, "نسخة العميل", is58);

        doc.Blocks.Add(new Paragraph(new Run("✂ -------------------------------- ✂"))
        {
            TextAlignment = TextAlignment.Center,
            FontWeight = FontWeights.Bold,
            FontSize = is58 ? 8.5 : 9.5,
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 10, 0, 10)
        });

        AppendReceiptCopy(doc, invoice, settings, "نسخة المطعم", is58);
        return doc;
    }

    private static FlowDocument CreateBaseDocument(bool is58)
    {
        double pageWidth = is58 ? 210 : 295; // WPF DIPs (~58mm or ~80mm thermal paper)
        double baseFontSize = is58 ? 9.5 : 11;

        return new FlowDocument
        {
            FlowDirection = FlowDirection.RightToLeft,
            PageWidth = pageWidth,
            PagePadding = new Thickness(is58 ? 6 : 10),
            ColumnWidth = pageWidth - 16,
            FontFamily = new FontFamily("Segoe UI, Tahoma"),
            FontSize = baseFontSize,
            Foreground = Brushes.Black,
            Background = Brushes.White
        };
    }

    private static void AppendReceiptCopy(FlowDocument doc, Invoice invoice, Setting settings, string copyLabel, bool is58)
    {
        double baseFontSize = is58 ? 9.5 : 11;

        // Copy Label Badge (نسخة العميل / نسخة المطعم)
        var copyBorder = new Border
        {
            BorderBrush = Brushes.Black,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 2, 8, 2),
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(245, 242, 250)),
            Child = new TextBlock
            {
                Text = copyLabel,
                FontWeight = FontWeights.Bold,
                FontSize = baseFontSize,
                Foreground = Brushes.Black,
                TextAlignment = TextAlignment.Center
            }
        };
        doc.Blocks.Add(new BlockUIContainer(copyBorder) { Margin = new Thickness(0, 0, 0, 4) });

        // Restaurant Logo if available
        var logoImg = MediaHelper.LoadSafeImage(settings.LogoPath, MediaHelper.DefaultLogoPath, settings.LogoBase64);
        if (logoImg != null)
        {
            var imgControl = new Image
            {
                Source = logoImg,
                Width = is58 ? 44 : 56,
                Height = is58 ? 44 : 56,
                Stretch = Stretch.Uniform
            };
            doc.Blocks.Add(new BlockUIContainer(imgControl)
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 3)
            });
        }

        // Restaurant Name (larger & clear)
        doc.Blocks.Add(new Paragraph(new Run(string.IsNullOrWhiteSpace(settings.RestaurantName) ? "مطعم السعيد" : settings.RestaurantName))
        {
            FontSize = is58 ? 14.5 : 17,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 1)
        });

        doc.Blocks.Add(new Paragraph(new Run("فاتورة مبيعات"))
        {
            FontSize = baseFontSize + 0.5,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 3)
        });

        doc.Blocks.Add(CreateDivider(is58));

        // Exact Ordered Invoice Metadata (All English Digits)
        AddMetaLine(doc, "رقم الفاتورة:", invoice.InvoiceNumber, baseFontSize, bold: true);
        AddMetaLine(doc, "التاريخ:", invoice.InvoiceDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), baseFontSize);
        AddMetaLine(doc, "الوقت:", invoice.InvoiceDate.ToString("HH:mm:ss", CultureInfo.InvariantCulture), baseFontSize);
        AddMetaLine(doc, "الكاشير:", string.IsNullOrWhiteSpace(invoice.CashierName) ? "-" : invoice.CashierName, baseFontSize);
        AddMetaLine(doc, "الزبون:", string.IsNullOrWhiteSpace(invoice.CustomerName) ? "زبون نقدي" : invoice.CustomerName, baseFontSize);
        AddMetaLine(doc, "نوع الطلب:", string.IsNullOrWhiteSpace(invoice.OrderType) ? "محلي" : invoice.OrderType, baseFontSize, bold: true);

        doc.Blocks.Add(CreateDivider(is58));

        // Items Table (Auto-sized for 58mm / 80mm)
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 2, 0, 3) };
        table.Columns.Add(new TableColumn { Width = new GridLength(is58 ? 78 : 118) });
        table.Columns.Add(new TableColumn { Width = new GridLength(is58 ? 30 : 38) });
        table.Columns.Add(new TableColumn { Width = new GridLength(is58 ? 38 : 50) });
        table.Columns.Add(new TableColumn { Width = new GridLength(is58 ? 46 : 62) });

        var headerGroup = new TableRowGroup();
        var headerRow = new TableRow { Background = new SolidColorBrush(Color.FromRgb(242, 238, 248)) };
        headerRow.Cells.Add(CreateCell("الوجبة", true, TextAlignment.Right, baseFontSize - 0.5));
        headerRow.Cells.Add(CreateCell("الكمية", true, TextAlignment.Center, baseFontSize - 0.5));
        headerRow.Cells.Add(CreateCell("السعر", true, TextAlignment.Center, baseFontSize - 0.5));
        headerRow.Cells.Add(CreateCell("الإجمالي", true, TextAlignment.Left, baseFontSize - 0.5));
        headerGroup.Rows.Add(headerRow);
        table.RowGroups.Add(headerGroup);

        var bodyGroup = new TableRowGroup();
        foreach (var item in invoice.Items)
        {
            var r = new TableRow();
            r.Cells.Add(CreateCell(item.ProductName, false, TextAlignment.Right, baseFontSize - 0.5));
            r.Cells.Add(CreateCell(Fmt(item.Quantity), false, TextAlignment.Center, baseFontSize - 0.5));
            r.Cells.Add(CreateCell(Fmt(item.UnitPrice), false, TextAlignment.Center, baseFontSize - 0.5));
            r.Cells.Add(CreateCell(Fmt(item.LineTotal), true, TextAlignment.Left, baseFontSize - 0.5));
            bodyGroup.Rows.Add(r);
        }
        table.RowGroups.Add(bodyGroup);
        doc.Blocks.Add(table);

        doc.Blocks.Add(CreateDivider(is58));

        // Totals (Show Discount / Tax / Delivery ONLY when > 0)
        bool hasAdjustments = invoice.DiscountAmount > 0 || invoice.TaxAmount > 0 || invoice.DeliveryFee > 0;
        if (!hasAdjustments)
        {
            AddMetaLine(doc, "الإجمالي:", Fmt(invoice.NetTotal), baseFontSize + 0.5, bold: true);
        }
        else
        {
            AddMetaLine(doc, "الإجمالي:", Fmt(invoice.SubTotal), baseFontSize);
            if (invoice.DiscountAmount > 0)
                AddMetaLine(doc, "الخصم:", Fmt(invoice.DiscountAmount), baseFontSize);
            if (invoice.TaxAmount > 0)
                AddMetaLine(doc, "الضريبة:", Fmt(invoice.TaxAmount), baseFontSize);
            if (invoice.DeliveryFee > 0)
                AddMetaLine(doc, "التوصيل:", Fmt(invoice.DeliveryFee), baseFontSize);
            AddMetaLine(doc, "الصافي:", Fmt(invoice.NetTotal), baseFontSize + 0.5, bold: true);
        }

        AddMetaLine(doc, "المدفوع:", Fmt(invoice.PaidAmount), baseFontSize);
        if (invoice.RemainingAmount > 0)
            AddMetaLine(doc, "المتبقي:", Fmt(invoice.RemainingAmount), baseFontSize);
        AddMetaLine(doc, "الباقي:", Fmt(invoice.ChangeAmount), baseFontSize);

        doc.Blocks.Add(CreateDivider(is58));

        AddMetaLine(doc, "طريقة الدفع:", invoice.PaymentMethod, baseFontSize, bold: true);

        doc.Blocks.Add(CreateDivider(is58));

        doc.Blocks.Add(new Paragraph(new Run(string.IsNullOrWhiteSpace(settings.ReceiptFooter) ? "شكرًا لزيارتكم" : settings.ReceiptFooter))
        {
            FontWeight = FontWeights.Bold,
            FontSize = baseFontSize,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 3, 0, 2)
        });
    }

    public void PrintOrPreview(Invoice invoice, bool silentIfPrinterConfigured = false)
    {
        var settings = AppSession.CurrentSettings;

        if (silentIfPrinterConfigured)
        {
            if (!UniversalPrintHelper.HasInstalledPrinters())
            {
                ToastService.ShowWarning(UniversalPrintHelper.NoPrinterMessage);
            }
            else if (!string.IsNullOrWhiteSpace(settings.PrinterName) || !string.IsNullOrWhiteSpace(UniversalPrintHelper.GetDefaultPrinterName()))
            {
                var targetPrinter = !string.IsNullOrWhiteSpace(settings.PrinterName)
                    ? settings.PrinterName
                    : UniversalPrintHelper.GetDefaultPrinterName();

                var cRes = PrintSingleInvoiceCopy(invoice, settings, "نسخة العميل", targetPrinter);
                var rRes = cRes.Success ? PrintSingleInvoiceCopy(invoice, settings, "نسخة المطعم", targetPrinter) : (Success: false, Message: cRes.Message);
                if (cRes.Success && rRes.Success)
                {
                    ToastService.ShowSuccess($"تمت طباعة نسختي الفاتورة {invoice.InvoiceNumber} (نسخة العميل + نسخة المطعم).");
                    return;
                }
            }
        }

        WindowGuard.ShowSingleModal(Application.Current?.MainWindow, () => new ReceiptPreviewWindow(invoice, settings, this));
    }

    public (bool Success, string Message) PrintInvoice(int invoiceId, bool interactiveFallback = false)
    {
        var invoice = new PosService().GetInvoiceById(invoiceId);
        if (invoice == null)
            return (false, "لم يتم العثور على الفاتورة المطلوبة في قاعدة البيانات.");

        var settings = AppSession.CurrentSettings;
        if (!UniversalPrintHelper.HasInstalledPrinters())
        {
            ToastService.ShowWarning(UniversalPrintHelper.NoPrinterMessage);
            if (interactiveFallback)
                WindowGuard.ShowSingleModal(Application.Current?.MainWindow, () => new ReceiptPreviewWindow(invoice, settings, this));
            return (false, UniversalPrintHelper.NoPrinterMessage);
        }

        var targetPrinter = !string.IsNullOrWhiteSpace(settings.PrinterName)
            ? settings.PrinterName
            : UniversalPrintHelper.GetDefaultPrinterName();

        if (!string.IsNullOrWhiteSpace(targetPrinter))
        {
            var customerCopy = PrintCustomerCopy(invoiceId, targetPrinter);
            if (customerCopy.Success)
            {
                var restaurantCopy = PrintRestaurantCopy(invoiceId, targetPrinter);
                if (restaurantCopy.Success)
                    return (true, $"تمت طباعة نسختي الفاتورة {invoice.InvoiceNumber} (نسخة العميل + نسخة المطعم) بنجاح.");
            }
        }

        if (interactiveFallback)
        {
            WindowGuard.ShowSingleModal(Application.Current?.MainWindow, () => new ReceiptPreviewWindow(invoice, settings, this));
            return (true, "تم فتح معاينة الطباعة.");
        }

        return (false, UniversalPrintHelper.NoPrinterMessage);
    }

    public (bool Success, string Message) PrintCustomerCopy(int invoiceId, string? printerNameOverride = null)
    {
        var invoice = new PosService().GetInvoiceById(invoiceId);
        if (invoice == null)
            return (false, "الفاتورة غير موجودة.");
        return PrintSingleInvoiceCopy(invoice, AppSession.CurrentSettings, "نسخة العميل", printerNameOverride);
    }

    public (bool Success, string Message) PrintRestaurantCopy(int invoiceId, string? printerNameOverride = null)
    {
        var invoice = new PosService().GetInvoiceById(invoiceId);
        if (invoice == null)
            return (false, "الفاتورة غير موجودة.");
        return PrintSingleInvoiceCopy(invoice, AppSession.CurrentSettings, "نسخة المطعم", printerNameOverride);
    }

    private (bool Success, string Message) PrintSingleInvoiceCopy(Invoice invoice, Setting settings, string copyLabel, string? printerNameOverride = null)
    {
        if (!UniversalPrintHelper.HasInstalledPrinters())
            return (false, UniversalPrintHelper.NoPrinterMessage);

        bool is58 = string.Equals(settings.PaperWidth, "58mm", StringComparison.OrdinalIgnoreCase);
        var printer = !string.IsNullOrWhiteSpace(printerNameOverride) ? printerNameOverride : settings.PrinterName;
        bool ok = UniversalPrintHelper.TryPrintSilent(
            () => BuildThermalReceiptDocument(invoice, settings, copyLabel),
            $"فاتورة {invoice.InvoiceNumber} - {copyLabel}",
            printer,
            isThermal: true,
            is58mm: is58);

        return ok
            ? (true, $"تمت طباعة {copyLabel} للفاتورة {invoice.InvoiceNumber}.")
            : (false, UniversalPrintHelper.NoPrinterMessage);
    }

    public (bool Success, string Message) PrintTestReceipt(Setting settings)
    {
        var sampleInvoice = new Invoice
        {
            InvoiceNumber = "000000-TEST",
            InvoiceDate = DateTime.Now,
            CashierName = AppSession.CurrentCashierName,
            CustomerName = "عميل اختبار الطباعة",
            OrderType = "محلي",
            PaymentMethod = PaymentMethods.Cash,
            SubTotal = 2500m,
            DiscountAmount = 0m,
            TaxAmount = 0m,
            DeliveryFee = 0m,
            NetTotal = 2500m,
            PaidAmount = 3000m,
            RemainingAmount = 0m,
            ChangeAmount = 500m,
            Items = new List<InvoiceItem>
            {
                new() { ProductCode = "101", ProductName = "وجبة اختبار رقم 1", Quantity = 1, UnitPrice = 1500m, LineTotal = 1500m },
                new() { ProductCode = "102", ProductName = "مشروب اختبار رقم 2", Quantity = 2, UnitPrice = 500m, LineTotal = 1000m }
            }
        };

        if (!UniversalPrintHelper.HasInstalledPrinters())
            return (false, UniversalPrintHelper.NoPrinterMessage);

        var targetPrinter = !string.IsNullOrWhiteSpace(settings.PrinterName)
            ? settings.PrinterName
            : UniversalPrintHelper.GetDefaultPrinterName();

        if (!string.IsNullOrWhiteSpace(targetPrinter))
        {
            var c = PrintSingleInvoiceCopy(sampleInvoice, settings, "نسخة العميل (تجربة)", targetPrinter);
            var r = c.Success ? PrintSingleInvoiceCopy(sampleInvoice, settings, "نسخة المطعم (تجربة)", targetPrinter) : (Success: false, Message: c.Message);
            if (c.Success && r.Success)
                return (true, $"تمت طباعة الفاتورة التجريبية بنجاح على الطابعة: {targetPrinter}");
        }

        WindowGuard.ShowSingleModal(Application.Current?.MainWindow, () => new ReceiptPreviewWindow(sampleInvoice, settings, this));
        return (true, "تم فتح معاينة الفاتورة التجريبية.");
    }

    public (bool Success, string Message) PrintTwoCopiesToDialog(PrintDialog printDialog, Invoice invoice, Setting settings)
    {
        bool is58 = string.Equals(settings.PaperWidth, "58mm", StringComparison.OrdinalIgnoreCase);
        try
        {
            // Always print Copy 1 (نسخة العميل) then Copy 2 (نسخة المطعم) for the exact same InvoiceNumber
            var customerDoc = BuildThermalReceiptDocument(invoice, settings, "نسخة العميل");
            UniversalPrintHelper.ApplySafePageGeometry(customerDoc, printDialog, isThermal: true, is58mm: is58);
            IDocumentPaginatorSource customerPaginator = customerDoc;
            printDialog.PrintDocument(customerPaginator.DocumentPaginator, $"فاتورة {invoice.InvoiceNumber} - نسخة العميل");

            var restaurantDoc = BuildThermalReceiptDocument(invoice, settings, "نسخة المطعم");
            UniversalPrintHelper.ApplySafePageGeometry(restaurantDoc, printDialog, isThermal: true, is58mm: is58);
            IDocumentPaginatorSource restaurantPaginator = restaurantDoc;
            printDialog.PrintDocument(restaurantPaginator.DocumentPaginator, $"فاتورة {invoice.InvoiceNumber} - نسخة المطعم");

            return (true, $"تمت طباعة نسختي الفاتورة {invoice.InvoiceNumber} بنجاح.");
        }
        catch (Exception ex)
        {
            return (false, $"تعذر إتمام الطباعة على الطابعة المختارة: {ex.Message}");
        }
    }

    public static List<string> GetInstalledPrinters() => UniversalPrintHelper.GetInstalledPrinters();

    private static string Fmt(decimal val)
    {
        return val % 1m == 0m
            ? val.ToString("0", CultureInfo.InvariantCulture)
            : val.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static Paragraph CreateDivider(bool is58)
    {
        return new Paragraph(new Run(is58 ? "--------------------------" : "------------------------------------"))
        {
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 2, 0, 2),
            Foreground = Brushes.Gray
        };
    }

    private static void AddMetaLine(FlowDocument doc, string label, string value, double fontSize, bool bold = false)
    {
        var p = new Paragraph
        {
            Margin = new Thickness(0, 1, 0, 1),
            FontSize = fontSize,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
        };
        p.Inlines.Add(new Run(label + " ") { FontWeight = FontWeights.SemiBold });
        p.Inlines.Add(new Run(value));
        doc.Blocks.Add(p);
    }

    private static TableCell CreateCell(string text, bool bold, TextAlignment alignment, double fontSize)
    {
        var p = new Paragraph(new Run(text))
        {
            Margin = new Thickness(2, 2, 2, 2),
            TextAlignment = alignment,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            FontSize = fontSize
        };
        return new TableCell(p)
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(220, 220, 220)),
            BorderThickness = new Thickness(0, 0, 0, 0.5)
        };
    }
}
