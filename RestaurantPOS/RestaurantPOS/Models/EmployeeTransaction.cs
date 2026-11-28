using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RestaurantPOS.Models;

public class EmployeeTransaction
{
    [Key]
    public int EmployeeTransactionId { get; set; }

    [Required, MaxLength(120)]
    public string EmployeeName { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal AgreedSalary { get; set; }

    [Required, MaxLength(60)]
    public string TransactionType { get; set; } = "سلفة على الراتب";

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAdvances { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalDeductions { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalBonuses { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal NetBalance { get; set; }

    [MaxLength(20)]
    public string BalanceStatus { get; set; } = "دائن";

    [MaxLength(20)]
    public string BillingMonth { get; set; } = string.Empty;

    [MaxLength(40)]
    public string PaymentMethod { get; set; } = "نقدي";

    public int? LinkedExpenseId { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "مكتمل";

    [MaxLength(300)]
    public string Notes { get; set; } = string.Empty;

    public DateTime TransactionDate { get; set; } = DateTime.Now;

    [MaxLength(120)]
    public string CreatedBy { get; set; } = string.Empty;
}
