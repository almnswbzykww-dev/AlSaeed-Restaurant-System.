using System.Windows;

namespace RestaurantPOS.Services;

/// <summary>
/// Prevents duplicate opening of windows/dialogs on rapid clicks or re-entrant events.
/// Ensures single-instance behavior per window type at a time and focuses any already-open instance.
/// </summary>
public static class WindowGuard
{
    private static readonly HashSet<Type> ActiveDialogs = new();

    public static bool TryFocusExisting<TWindow>() where TWindow : Window
    {
        if (Application.Current == null) return false;
        var existing = Application.Current.Windows.OfType<TWindow>().FirstOrDefault(w => w.IsVisible);
        if (existing == null) return false;

        if (existing.WindowState == WindowState.Minimized)
            existing.WindowState = WindowState.Normal;
        existing.Activate();
        existing.Focus();
        return true;
    }

    public static bool? ShowSingleModal<TWindow>(Window? owner, Func<TWindow> factory) where TWindow : Window
    {
        var type = typeof(TWindow);
        if (ActiveDialogs.Contains(type) || TryFocusExisting<TWindow>())
            return null;

        ActiveDialogs.Add(type);
        try
        {
            var win = factory();
            if (win.Owner == null && owner != null && owner != win && owner.IsLoaded)
                win.Owner = owner;
            return win.ShowDialog();
        }
        finally
        {
            ActiveDialogs.Remove(type);
        }
    }
}
