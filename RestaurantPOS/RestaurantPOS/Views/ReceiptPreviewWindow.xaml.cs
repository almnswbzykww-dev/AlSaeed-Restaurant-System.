using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RestaurantPOS.Controls;
using RestaurantPOS.Models;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class ReceiptPreviewWindow : Window
{
    private readonly Invoice _invoice;
    private readonly Setting _settings;
    private readonly ThermalReceiptService _receiptService;

    public ReceiptPreviewWindow(Invoice invoice, Setting settings, ThermalReceiptService receiptService)
    {
        InitializeComponent();
        _invoice = invoice;
        _settings = settings;
        _receiptService = receiptService;
        TitleText.Text = $"معاينة الفاتورة الحرارية ({settings.PaperWidth}) - {invoice.InvoiceNumber} (نسخة العميل + نسخة المطعم)";
        DocViewer.Document = _receiptService.BuildDualCopyPreviewDocument(_invoice, _settings);
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void PrintButton_Click(object sender, RoutedEventArgs e)
    {
        if (!UniversalPrintHelper.HasInstalledPrinters())
        {
            ToastService.ShowWarning(UniversalPrintHelper.NoPrinterMessage);
            ConfirmDialogWindow.Alert(this, "تنبيه الطابعة", UniversalPrintHelper.NoPrinterMessage);
            return;
        }

        try
        {
            var dialog = new PrintDialog();
            var queue = UniversalPrintHelper.TryResolvePrinterQueue(_settings.PrinterName);
            if (queue != null)
            {
                try { dialog.PrintQueue = queue; }
                catch (Exception ex)
                {
                    AppLogger.LogWarning("ReceiptPreviewWindow.PrintQueue", "Could not pre-assign print queue.", ex);
                }
            }

            if (dialog.ShowDialog() == true)
            {
                var res = _receiptService.PrintTwoCopiesToDialog(dialog, _invoice, _settings);
                if (res.Success)
                    ToastService.ShowSuccess($"تمت طباعة نسختي الفاتورة {_invoice.InvoiceNumber} (نسخة العميل + نسخة المطعم) بنجاح.");
                else
                    ToastService.ShowError(res.Message);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("ReceiptPreviewWindow.PrintButton_Click", ex);
            ToastService.ShowError($"تعذر فتح نافذة الطابعة: {ex.Message}");
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
