using System.ComponentModel.DataAnnotations;

namespace RestaurantPOS.Models;

public class AuditLog
{
    [Key]
    public int LogId { get; set; }

    public int? UserId { get; set; }

    [MaxLength(80)]
    public string Username { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(80)]
    public string EntityName { get; set; } = string.Empty;

    public int? EntityId { get; set; }

    [MaxLength(500)]
    public string Details { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
