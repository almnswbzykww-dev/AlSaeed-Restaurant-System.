using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using RestaurantPOS.Services;

namespace RestaurantPOS.Controls;

public partial class ToastBanner : UserControl
{
    private readonly DispatcherTimer _hideTimer;

    public ToastBanner()
    {
        InitializeComponent();
        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            Visibility = Visibility.Collapsed;
        };

        ToastService.ToastRequested += OnToastRequested;
        Unloaded += (_, _) => ToastService.ToastRequested -= OnToastRequested;
    }

    private void OnToastRequested(string message, ToastType type)
    {
        Dispatcher.Invoke(() =>
        {
            ToastMessageText.Text = message;
            ToastBorder.Background = type switch
            {
                ToastType.Success => (Brush)FindResource("SuccessBrush"),
                ToastType.Warning => (Brush)FindResource("WarningBrush"),
                ToastType.Error => (Brush)FindResource("DangerBrush"),
                _ => (Brush)FindResource("PurplePrimaryBrush")
            };
            Visibility = Visibility.Visible;
            _hideTimer.Stop();
            _hideTimer.Start();
        });
    }
}
