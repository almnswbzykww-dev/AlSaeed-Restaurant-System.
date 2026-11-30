using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace RestaurantPOS.Controls;

public partial class ConfirmDialogWindow : Window
{
    public ConfirmDialogWindow(string title, string message, bool isAlertOnly = false, bool isDanger = false)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;

        if (isDanger)
        {
            if (TryFindResource("DangerBrush") is Brush dangerBrush)
                IconCircle.Background = dangerBrush;
            else
                IconCircle.Background = new SolidColorBrush(Color.FromRgb(198, 40, 56));
            IconGlyph.Text = "!";
        }

        if (isAlertOnly)
        {
            NoBtn.Visibility = Visibility.Collapsed;
            YesBtn.Content = "موافق ✓";
            if (TryFindResource("PrimaryButtonStyle") is Style primaryStyle)
                YesBtn.Style = primaryStyle;
        }
    }

    public static bool Ask(Window? owner, string title, string message, bool isDanger = false)
    {
        var dlg = new ConfirmDialogWindow(title, message, isAlertOnly: false, isDanger: isDanger);
        if (owner != null && owner.IsVisible) dlg.Owner = owner;
        return dlg.ShowDialog() == true;
    }

    public static void Alert(Window? owner, string title, string message, bool isDanger = false)
    {
        var dlg = new ConfirmDialogWindow(title, message, isAlertOnly: true, isDanger: isDanger);
        if (owner != null && owner.IsVisible) dlg.Owner = owner;
        dlg.ShowDialog();
    }

    private void Header_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void YesBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void NoBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
