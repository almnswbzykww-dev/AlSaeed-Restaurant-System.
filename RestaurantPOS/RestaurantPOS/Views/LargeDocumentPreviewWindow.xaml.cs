using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using RestaurantPOS.Printing;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class LargeDocumentPreviewWindow : Window
{
    private readonly Func<FlowDocument> _documentFactory;
    private readonly string _printJobName;

    public LargeDocumentPreviewWindow(string windowTitle, string printJobName, Func<FlowDocument> documentFactory)
    {
        InitializeComponent();
        _documentFactory = documentFactory;
        _printJobName = printJobName;
        WindowTitleText.Text = windowTitle;
        DocViewer.Document = _documentFactory();
    }

    private void PrintButton_Click(object sender, RoutedEventArgs e)
    {
        var res = UniversalPrintHelper.PrintInteractive(
            _documentFactory,
            _printJobName,
            AppSession.CurrentSettings?.PrinterName,
            isThermal: false,
            is58mm: false);

        if (res.Success)
        {
            ToastService.ShowSuccess("تم إرسال السند إلى الطابعة بنجاح.");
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
