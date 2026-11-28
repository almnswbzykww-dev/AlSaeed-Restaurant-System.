using System.ComponentModel.DataAnnotations;

namespace RestaurantPOS.Models;

public class User
{
    [Key]
    public int UserId { get; set; }

    [Required, MaxLength(60)]
    public string Username { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string DisplayName { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Cashier;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string RoleArabic => Role == UserRole.Admin ? "مدير النظام" : "كاشير";
}
