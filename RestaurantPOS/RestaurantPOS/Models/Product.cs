using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows.Media;
using RestaurantPOS.Services;

namespace RestaurantPOS.Models;

public class Product
{
    [Key]
    public int ProductId { get; set; }

    [Required, MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Category? Category { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Required, MaxLength(40)]
    public string Unit { get; set; } = "وجبة";

    [Column(TypeName = "decimal(5,2)")]
    public decimal TaxRate { get; set; } = 0m;

    public bool IsActive { get; set; } = true;

    [MaxLength(500)]
    public string? ImagePath { get; set; }

    [MaxLength(30)]
    public string? IconKey { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal CurrentStock { get; set; } = 0m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal ReorderLevel { get; set; } = 10m;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    [NotMapped]
    public string CategoryName => Category?.Name ?? string.Empty;

    [NotMapped]
    public bool IsLowStock => IsActive && CurrentStock <= ReorderLevel;

    [NotMapped]
    public string ResolvedIconKey => MealIconHelper.ResolveIconKey(Name, CategoryName, IconKey);

    [NotMapped]
    public Geometry IconGeometry => MealIconHelper.GetGeometry(Name, CategoryName, IconKey);

    [NotMapped]
    public Brush IconBrush => MealIconHelper.GetForegroundBrush(Name, CategoryName, IconKey);

    [NotMapped]
    public Brush IconBgBrush => MealIconHelper.GetBackgroundBrush(Name, CategoryName, IconKey);

    [NotMapped]
    public Brush IconBorderBrush => MealIconHelper.GetBorderBrush(Name, CategoryName, IconKey);
}
