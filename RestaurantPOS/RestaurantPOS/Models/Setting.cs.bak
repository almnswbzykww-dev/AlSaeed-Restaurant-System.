using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantPOS.Models;

public class Setting
{
    [Key]
    public int SettingId { get; set; }

    [Required, MaxLength(150)]
    public string RestaurantName { get; set; } = "مطعم السعيد";

    [MaxLength(200)]
    public string Subtitle { get; set; } = "نظام الكاشير وإدارة المطعم";

    [MaxLength(500)]
    public string? LogoPath { get; set; }

    public string? LogoBase64 { get; set; }

    [MaxLength(500)]
    public string? HeroImagePath { get; set; }

    public string? HeroImageBase64 { get; set; }

    [MaxLength(250)]
    public string Address { get; set; } = "الشارع الرئيسي - بجانب المركز التجاري";

    [MaxLength(40)]
    public string Phone { get; set; } = "770000000";

    [MaxLength(250)]
    public string ReceiptFooter { get; set; } = "شكرًا لزيارتكم";

    [MaxLength(20)]
    public string CurrencySymbol { get; set; } = string.Empty;

    public bool TaxEnabled { get; set; } = true;

    [Column(TypeName = "decimal(5,2)")]
    public decimal DefaultTaxRate { get; set; } = 15m;

    public bool DeliveryFeeEnabled { get; set; } = false;

    [Column(TypeName = "decimal(18,2)")]
    public decimal DefaultDeliveryFee { get; set; } = 0m;

    [MaxLength(150)]
    public string? PrinterName { get; set; }

    [Required, MaxLength(10)]
    public string PaperWidth { get; set; } = "80mm";

    public bool AutoPrintOnSave { get; set; } = false;

    [MaxLength(500)]
    public string? BackupDirectory { get; set; }

    [MaxLength(500)]
    public string? CashierPermissions { get; set; }
}
