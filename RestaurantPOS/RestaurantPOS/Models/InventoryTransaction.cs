using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantPOS.Models;

public class InventoryTransaction
{
    [Key]
    public int TransactionId { get; set; }

    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }

    [Required, MaxLength(150)]
    public string ProductName { get; set; } = string.Empty;

    public InventoryTransactionType TransactionType { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal QuantityChange { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal StockBefore { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal StockAfter { get; set; }

    [MaxLength(40)]
    public string? ReferenceType { get; set; }

    public int? ReferenceId { get; set; }

    [MaxLength(250)]
    public string? Notes { get; set; }

    public int UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [NotMapped]
    public string TransactionTypeArabic => TransactionType switch
    {
        InventoryTransactionType.Sale => "بيع",
        InventoryTransactionType.Purchase => "شراء",
        InventoryTransactionType.Adjustment => "تعديل مخزون",
        InventoryTransactionType.Return => "مرتجع",
        _ => "أخرى"
    };
}
