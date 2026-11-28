using System.Windows;
using System.Windows.Input;
using RestaurantPOS.Services;

namespace RestaurantPOS.Views;

public partial class InputPromptWindow : Window
{
    public string InputText => ValueBox.Text;

    public InputPromptWindow(string title, string prompt, string defaultValue = "")
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        PromptLabel.Text = prompt;
        ValueBox.Text = defaultValue;
        Loaded += (_, _) =>
        {
            ValueBox.Focus();
            ValueBox.SelectAll();
        };
    }

    public static string? Ask(Window? owner, string title, string prompt, string defaultValue = "")
    {
        InputPromptWindow? dialog = null;
        var res = WindowGuard.ShowSingleModal(owner, () =>
        {
            dialog = new InputPromptWindow(title, prompt, defaultValue);
            return dialog;
        });
        return res == true && dialog != null ? dialog.InputText : null;
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void OkBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
