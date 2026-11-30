using System.Printing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RestaurantPOS.Services;

namespace RestaurantPOS.Printing;

/// <summary>
/// Universal printer discovery and safe FlowDocument printing helper.
/// Compatible with USB thermal printers, network/shared printers, PDF virtual printers,
/// and all Windows printer driver versions without throwing unhandled PrintQueue exceptions.
/// </summary>
public static class UniversalPrintHelper
{
    public const string NoPrinterMessage =
        "لم يتم العثور على طابعة. يرجى توصيل الطابعة أو اختيار طابعة من الإعدادات.";

    private static readonly EnumeratedPrintQueueTypes[] AllQueueFlags =
    [
        EnumeratedPrintQueueTypes.Local,
        EnumeratedPrintQueueTypes.Connections
    ];

    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetDefaultPrinter(string pszPrinter);

    public static List<string> GetInstalledPrinters()
    {
        var result = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var server = new LocalPrintServer();
            foreach (var q in server.GetPrintQueues(AllQueueFlags))
            {
                if (!string.IsNullOrWhiteSpace(q.FullName))
                    result.Add(q.FullName);
                else if (!string.IsNullOrWhiteSpace(q.Name))
                    result.Add(q.Name);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("UniversalPrintHelper.GetInstalledPrinters.Enum", "Print queue enumeration failed.", ex);
        }

        try
        {
            var def = LocalPrintServer.GetDefaultPrintQueue();
            if (def != null)
            {
                if (!string.IsNullOrWhiteSpace(def.FullName))
                    result.Add(def.FullName);
                else if (!string.IsNullOrWhiteSpace(def.Name))
                    result.Add(def.Name);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("UniversalPrintHelper.GetInstalledPrinters.Default", "Could not read default print queue.", ex);
        }

        return result.ToList();
    }

    public static bool HasInstalledPrinters() => GetInstalledPrinters().Count > 0;

    public static string? GetDefaultPrinterName()
    {
        try
        {
            var def = LocalPrintServer.GetDefaultPrintQueue();
            if (def == null) return null;
            return !string.IsNullOrWhiteSpace(def.FullName) ? def.FullName : def.Name;
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("UniversalPrintHelper.GetDefaultPrinterName", "Default printer query failed.", ex);
            return null;
        }
    }

    public static bool TrySetWindowsDefaultPrinter(string? printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName)) return false;
        try
        {
            return SetDefaultPrinter(printerName.Trim());
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("UniversalPrintHelper.TrySetWindowsDefaultPrinter", $"Failed setting default printer '{printerName}'", ex);
            return false;
        }
    }

    public static PrintQueue? TryResolvePrinterQueue(string? preferredPrinterName)
    {
        try
        {
            using var server = new LocalPrintServer();
            if (!string.IsNullOrWhiteSpace(preferredPrinterName))
            {
                var target = preferredPrinterName.Trim();
                var queues = server.GetPrintQueues(AllQueueFlags).ToList();
                var match = queues.FirstOrDefault(q =>
                    string.Equals(q.FullName, target, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(q.Name, target, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    return match;
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("UniversalPrintHelper.TryResolvePrinterQueue.Lookup", $"Could not resolve queue '{preferredPrinterName}'", ex);
        }

        try
        {
            return LocalPrintServer.GetDefaultPrintQueue();
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("UniversalPrintHelper.TryResolvePrinterQueue.Default", "Default print queue unavailable.", ex);
            return null;
        }
    }

    public static double SafeDimension(double value, double fallback, double min, double max)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value < min || value > max)
            return fallback;
        return value;
    }

    public static void ApplySafePageGeometry(FlowDocument doc, PrintDialog dlg, bool isThermal, bool is58mm)
    {
        if (isThermal)
        {
            double defaultWidth = is58mm ? 210d : 295d;
            double pageWidth = SafeDimension(dlg.PrintableAreaWidth, defaultWidth, 160d, 360d);
            double pageHeight = SafeDimension(dlg.PrintableAreaHeight, 1000d, 220d, 10000d);

            doc.PageWidth = pageWidth;
            doc.PageHeight = pageHeight;
            doc.PagePadding = new Thickness(is58mm ? 6 : 10);
            doc.ColumnWidth = Math.Max(140d, pageWidth - (is58mm ? 12d : 20d));
            doc.ColumnGap = 0;
            doc.IsColumnWidthFlexible = false;
        }
        else
        {
            double pageWidth = SafeDimension(dlg.PrintableAreaWidth, 793.7d, 400d, 1600d);
            double pageHeight = SafeDimension(dlg.PrintableAreaHeight, 1122.5d, 500d, 2400d);

            doc.PageWidth = pageWidth;
            doc.PageHeight = pageHeight;
            doc.PagePadding = new Thickness(36);
            doc.ColumnWidth = Math.Max(340d, pageWidth - 72d);
            doc.ColumnGap = 0;
            doc.IsColumnWidthFlexible = false;
        }

        doc.Background ??= Brushes.White;
    }

    public static (bool Success, bool Cancelled, string Message) PrintInteractive(
        Func<FlowDocument> documentFactory,
        string jobName,
        string? preferredPrinterName = null,
        bool isThermal = false,
        bool is58mm = false)
    {
        if (!HasInstalledPrinters())
            return (false, false, NoPrinterMessage);

        try
        {
            var dlg = new PrintDialog();
            var resolvedQueue = TryResolvePrinterQueue(preferredPrinterName);
            if (resolvedQueue != null)
            {
                try
                {
                    dlg.PrintQueue = resolvedQueue;
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning("UniversalPrintHelper.PrintInteractive.Queue", "Pre-assigning PrintQueue skipped.", ex);
                }
            }

            if (dlg.ShowDialog() != true)
                return (false, true, "تم إلغاء الطباعة.");

            var printDoc = documentFactory();
            ApplySafePageGeometry(printDoc, dlg, isThermal, is58mm);

            IDocumentPaginatorSource paginator = printDoc;
            dlg.PrintDocument(paginator.DocumentPaginator, jobName);
            return (true, false, "تمت الطباعة بنجاح.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("UniversalPrintHelper.PrintInteractive", ex);
            return (false, false, $"تعذر الاتصال بالطابعة: {ex.Message}");
        }
    }

    public static bool TryPrintSilent(
        Func<FlowDocument> documentFactory,
        string jobName,
        string? preferredPrinterName,
        bool isThermal = false,
        bool is58mm = false)
    {
        try
        {
            var queue = TryResolvePrinterQueue(preferredPrinterName);
            if (queue == null) return false;

            try
            {
                queue.Refresh();
                if (queue.IsOffline || queue.IsInError)
                    return false;
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning("UniversalPrintHelper.TryPrintSilent.Refresh", "Queue status refresh unsupported.", ex);
            }

            var dlg = new PrintDialog { PrintQueue = queue };
            var printDoc = documentFactory();
            ApplySafePageGeometry(printDoc, dlg, isThermal, is58mm);

            IDocumentPaginatorSource paginator = printDoc;
            dlg.PrintDocument(paginator.DocumentPaginator, jobName);
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("UniversalPrintHelper.TryPrintSilent", $"Silent print failed for job '{jobName}'", ex);
            return false;
        }
    }
}
