namespace RestaurantPOS.Services;

public enum ToastType
{
    Success,
    Warning,
    Error,
    Info
}

public static class ToastService
{
    public static event Action<string, ToastType>? ToastRequested;

    public static void ShowSuccess(string message) => ToastRequested?.Invoke($"✓ {message}", ToastType.Success);
    public static void ShowWarning(string message) => ToastRequested?.Invoke($"⚠ {message}", ToastType.Warning);
    public static void ShowError(string message) => ToastRequested?.Invoke($"✕ {message}", ToastType.Error);
    public static void ShowInfo(string message) => ToastRequested?.Invoke(message, ToastType.Info);
}
