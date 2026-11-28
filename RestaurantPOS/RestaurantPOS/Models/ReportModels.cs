namespace RestaurantPOS.Models;

public class DailySalesSummary
{
    public DateTime Date { get; set; }
    public int InvoiceCount { get; set; }
    public decimal GrossSales { get; set; }
    public decimal Discounts { get; set; }
    public decimal NetSales { get; set; }
    public decimal CashTotal { get; set; }
    public decimal TransferTotal { get; set; }
    public decimal BankTotal { get; set; }
    public decimal ExpensesTotal { get; set; }
    public decimal NetIncome => NetSales - ExpensesTotal;
}

public class ReportRow
{
    public string Col1 { get; set; } = string.Empty;
    public string Col2 { get; set; } = string.Empty;
    public string Col3 { get; set; } = string.Empty;
    public string Col4 { get; set; } = string.Empty;
    public string Col5 { get; set; } = string.Empty;
    public string Col6 { get; set; } = string.Empty;
}

public class ReportResult
{
    public string Title { get; set; } = string.Empty;
    public List<string> Headers { get; set; } = new();
    public List<ReportRow> Rows { get; set; } = new();
    public string SummaryLine { get; set; } = string.Empty;
}
