using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantPOS.Models;

public class Payment
{
    [Key]
    public int PaymentId { get; set; }

    public int InvoiceId { get; set; }

    [ForeignKey(nameof(InvoiceId))]
    public Invoice? Invoice { get; set; }

    [Required, MaxLength(40)]
    public string Method { get; set; } = PaymentMethods.Cash;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    public DateTime PaidAt { get; set; } = DateTime.Now;

    public int UserId { get; set; }
}
