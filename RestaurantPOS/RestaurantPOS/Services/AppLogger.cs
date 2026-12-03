using System.IO;
using System.Text;

namespace RestaurantPOS.Services;

public static class AppLogger
{
    private static readonly object LogLock = new();

    public static string LogDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SaeedRestaurant",
        "Logs");

    public static string LogFilePath => Path.Combine(LogDirectory, "app.log");

    public static void LogInfo(string context, string message)
        => WriteEntry("INFO", context, message, null);

    public static void LogWarning(string context, string message, Exception? ex = null)
        => WriteEntry("WARN", context, message, ex);

    public static void LogError(string context, Exception ex, string? extraMessage = null)
        => WriteEntry("ERROR", context, extraMessage ?? ex.Message, ex);

    private static void WriteEntry(string level, string context, string message, Exception? ex)
    {
        try
        {
            lock (LogLock)
            {
                if (!Directory.Exists(LogDirectory))
                    Directory.CreateDirectory(LogDirectory);

                var sb = new StringBuilder();
                sb.Append('[')
                  .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture))
                  .Append("] [")
                  .Append(level)
                  .Append("] [")
                  .Append(context)
                  .Append("] ")
                  .AppendLine(message);

                if (ex != null)
                {
                    sb.AppendLine($"  Exception: {ex.GetType().FullName}: {ex.Message}");
                    if (!string.IsNullOrWhiteSpace(ex.StackTrace))
                        sb.AppendLine(ex.StackTrace);
                    if (ex.InnerException != null)
                        sb.AppendLine($"  Inner: {ex.InnerException.GetType().FullName}: {ex.InnerException.Message}");
                }

                File.AppendAllText(LogFilePath, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Logging itself must never crash the application
        }
    }
}
