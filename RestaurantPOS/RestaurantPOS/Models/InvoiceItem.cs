using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows.Media;
using RestaurantPOS.Services;

namespace RestaurantPOS.Models;

public class InvoiceItem
{
    [Key]
    public int InvoiceItemId { get; set; }

    public int InvoiceId { get; set; }

    [ForeignKey(nameof(InvoiceId))]
    public Invoice? Invoice { get; set; }

    public int ProductId { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }

    [Required, MaxLength(30)]
    public string ProductCode { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string CategoryName { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? IconKey { get; set; }

    [MaxLength(40)]
    public string Unit { get; set; } = "وجبة";

    [Column(TypeName = "decimal(18,2)")]
    public decimal Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DiscountAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LineTotal { get; set; }

    [NotMapped]
    public string ResolvedIconKey => MealIconHelper.ResolveIconKey(ProductName, CategoryName, IconKey);

    [NotMapped]
    public Geometry IconGeometry => MealIconHelper.GetGeometry(ProductName, CategoryName, IconKey);

    [NotMapped]
    public Brush IconBrush => MealIconHelper.GetForegroundBrush(ProductName, CategoryName, IconKey);

    [NotMapped]
    public Brush IconBgBrush => MealIconHelper.GetBackgroundBrush(ProductName, CategoryName, IconKey);

    [NotMapped]
    public Brush IconBorderBrush => MealIconHelper.GetBorderBrush(ProductName, CategoryName, IconKey);
}
