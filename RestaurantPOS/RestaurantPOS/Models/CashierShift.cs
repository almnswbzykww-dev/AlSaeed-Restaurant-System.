using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantPOS.Models;

public class CashierShift
{
    [Key]
    public int ShiftId { get; set; }

    public int UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [Required, MaxLength(120)]
    public string CashierName { get; set; } = string.Empty;

    public DateTime OpenedAt { get; set; } = DateTime.Now;

    public DateTime? ClosedAt { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal OpeningBalance { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ExpectedBalance { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ActualBalance { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Difference { get; set; }

    public int TotalInvoices { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalSales { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal CashSales { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TransferSales { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BankSales { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalExpenses { get; set; }

    public ShiftStatus Status { get; set; } = ShiftStatus.Open;

    [MaxLength(300)]
    public string? Notes { get; set; }

    [NotMapped]
    public string StatusArabic => Status == ShiftStatus.Open ? "مفتوحة" : "مغلقة";

    [NotMapped]
    public string OpenedAtDisplay => RestaurantPOS.Services.AppSession.FormatArabicDateTime12H(OpenedAt);

    [NotMapped]
    public string ClosedAtDisplay => ClosedAt.HasValue
        ? RestaurantPOS.Services.AppSession.FormatArabicDateTime12H(ClosedAt.Value)
        : "مفتوحة حاليًا";
}
