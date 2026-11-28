using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantPOS.Models;

[Table("Inventory")]
public class InventoryRecord
{
    [Key]
    public int InventoryId { get; set; }

    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal CurrentQuantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ReorderLevel { get; set; } = 10m;

    [Required, MaxLength(40)]
    public string Unit { get; set; } = "وجبة";

    public DateTime LastUpdated { get; set; } = DateTime.Now;
}
