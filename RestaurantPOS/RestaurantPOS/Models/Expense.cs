using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantPOS.Models;

public class Expense
{
    [Key]
    public int ExpenseId { get; set; }

    [Required, MaxLength(80)]
    public string Category { get; set; } = "أخرى";

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [MaxLength(300)]
    public string Description { get; set; } = string.Empty;

    public DateTime ExpenseDate { get; set; } = DateTime.Now;

    [MaxLength(120)]
    public string RecipientName { get; set; } = string.Empty;

    [MaxLength(40)]
    public string PaymentMethod { get; set; } = "نقدي";

    [MaxLength(20)]
    public string BillingMonth { get; set; } = string.Empty;

    [MaxLength(60)]
    public string ReferenceNo { get; set; } = string.Empty;

    [MaxLength(80)]
    public string SubType { get; set; } = string.Empty;

    public int? LinkedEmpTxId { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "مكتمل";

    public int UserId { get; set; }

    [MaxLength(120)]
    public string UserName { get; set; } = string.Empty;

    public int? ShiftId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [MaxLength(40)]
    public string VoucherKind { get; set; } = "سند صرف";

    [MaxLength(100)]
    public string PropertyType { get; set; } = string.Empty;

    [MaxLength(40)]
    public string DueDateText { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal? PreviousReading { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? CurrentReading { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? Consumption { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? TotalDue { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? RemainingAmount { get; set; }
}
