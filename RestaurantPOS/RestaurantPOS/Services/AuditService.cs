using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public static class AuditService
{
    public static void Log(string action, string entityName, int? entityId, string details)
    {
        try
        {
            using var db = new AppDbContext();
            db.AuditLogs.Add(new AuditLog
            {
                UserId = AppSession.CurrentUser?.UserId,
                Username = AppSession.CurrentUser?.Username ?? "system",
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Details = details,
                CreatedAt = DateTime.Now
            });
            db.SaveChanges();
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("AuditService.Log", $"Failed to record audit entry '{action}' on '{entityName}'", ex);
        }
    }
}
