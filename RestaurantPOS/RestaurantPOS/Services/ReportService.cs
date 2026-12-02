using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class ReportService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public DailySalesSummary GetDailySalesSummary(DateTime date, int? cashierUserId = null)
    {
        using var db = new AppDbContext();
        var start = date.Date;
        var end = start.AddDays(1);

        var invQ = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= start && i.InvoiceDate < end && i.Status == InvoiceStatus.Completed);
        if (cashierUserId.HasValue)
            invQ = invQ.Where(i => i.UserId == cashierUserId.Value);

        var invoices = invQ.ToList();

        var expQ = db.Expenses.AsNoTracking()
            .Where(e => e.ExpenseDate >= start && e.ExpenseDate < end);
        if (cashierUserId.HasValue)
            expQ = expQ.Where(e => e.UserId == cashierUserId.Value);

        var expenses = expQ.Select(e => e.Amount).AsEnumerable().Sum();

        return new DailySalesSummary
        {
            Date = start,
            InvoiceCount = invoices.Count,
            GrossSales = invoices.Sum(i => i.SubTotal),
            Discounts = invoices.Sum(i => i.DiscountAmount),
            NetSales = invoices.Sum(i => i.NetTotal),
            CashTotal = invoices.Where(i => i.PaymentMethod == PaymentMethods.Cash).Sum(i => i.NetTotal),
            TransferTotal = invoices.Where(i => i.PaymentMethod == PaymentMethods.Transfer).Sum(i => i.NetTotal),
            BankTotal = invoices.Where(i => i.PaymentMethod == PaymentMethods.Bank || i.PaymentMethod == PaymentMethods.Card).Sum(i => i.NetTotal),
            ExpensesTotal = expenses
        };
    }

    public ReportResult BuildReport(string reportKey, DateTime fromDate, DateTime toDate)
    {
        using var db = new AppDbContext();
        var start = fromDate.Date;
        var toDay = toDate.Date;
        if (start > toDay)
            (start, toDay) = (toDay, start);
        var end = toDay.AddDays(1);

        return reportKey switch
        {
            "DailySales" => BuildDailySalesReport(db, start, end),
            "MonthlySales" => BuildMonthlySalesReport(db, start, end),
            "CashierSales" => BuildCashierSalesReport(db, start, end),
            "TopProducts" => BuildTopProductsReport(db, start, end),
            "Expenses" => BuildExpensesReport(db, start, end),
            "Profits" => BuildProfitsReport(db, start, end),
            "PaymentMethods" => BuildPaymentMethodsReport(db, start, end),
            "Inventory" => BuildInventoryReport(db),
            "Invoices" => BuildInvoicesReport(db, start, end),
            _ => BuildDailySalesReport(db, start, end)
        };
    }

    private static ReportResult BuildDailySalesReport(AppDbContext db, DateTime start, DateTime end)
    {
        var invoices = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= start && i.InvoiceDate < end && i.Status == InvoiceStatus.Completed)
            .ToList();

        var grouped = invoices
            .GroupBy(i => i.InvoiceDate.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new ReportRow
            {
                Col1 = g.Key.ToString("dd/MM/yyyy", Inv),
                Col2 = g.Count().ToString(Inv),
                Col3 = g.Where(x => x.PaymentMethod == PaymentMethods.Cash).Sum(x => x.NetTotal).ToString("N2", Inv),
                Col4 = g.Where(x => x.PaymentMethod != PaymentMethods.Cash).Sum(x => x.NetTotal).ToString("N2", Inv),
                Col5 = g.Sum(x => x.DiscountAmount).ToString("N2", Inv),
                Col6 = g.Sum(x => x.NetTotal).ToString("N2", Inv)
            }).ToList();

        return new ReportResult
        {
            Title = "تقرير المبيعات اليومية",
            Headers = new() { "التاريخ", "عدد الفواتير", "النقدي", "التحويل والشبكة", "الخصومات", "صافي المبيعات" },
            Rows = grouped,
            SummaryLine = string.Format(Inv, "إجمالي المبيعات: {0:N2} | عدد الفواتير: {1}", invoices.Sum(i => i.NetTotal), invoices.Count)
        };
    }

    private static ReportResult BuildMonthlySalesReport(AppDbContext db, DateTime start, DateTime end)
    {
        var invoices = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= start && i.InvoiceDate < end && i.Status == InvoiceStatus.Completed)
            .ToList();

        var grouped = invoices
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .OrderByDescending(g => g.Key.Year).ThenByDescending(g => g.Key.Month)
            .Select(g => new ReportRow
            {
                Col1 = string.Format(Inv, "{0}-{1:D2}", g.Key.Year, g.Key.Month),
                Col2 = g.Count().ToString(Inv),
                Col3 = g.Sum(x => x.SubTotal).ToString("N2", Inv),
                Col4 = g.Sum(x => x.DiscountAmount).ToString("N2", Inv),
                Col5 = g.Sum(x => x.TaxAmount).ToString("N2", Inv),
                Col6 = g.Sum(x => x.NetTotal).ToString("N2", Inv)
            }).ToList();

        return new ReportResult
        {
            Title = "تقرير المبيعات الشهرية",
            Headers = new() { "الشهر", "عدد الفواتير", "الإجمالي", "الخصم", "الضريبة", "الصافي" },
            Rows = grouped,
            SummaryLine = string.Format(Inv, "إجمالي الفترة: {0:N2}", invoices.Sum(i => i.NetTotal))
        };
    }

    private static ReportResult BuildCashierSalesReport(AppDbContext db, DateTime start, DateTime end)
    {
        var invoices = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= start && i.InvoiceDate < end && i.Status == InvoiceStatus.Completed)
            .ToList();

        var grouped = invoices
            .GroupBy(i => i.CashierName)
            .OrderByDescending(g => g.Sum(x => x.NetTotal))
            .Select(g => new ReportRow
            {
                Col1 = g.Key,
                Col2 = g.Count().ToString(Inv),
                Col3 = g.Where(x => x.PaymentMethod == PaymentMethods.Cash).Sum(x => x.NetTotal).ToString("N2", Inv),
                Col4 = g.Where(x => x.PaymentMethod == PaymentMethods.Transfer).Sum(x => x.NetTotal).ToString("N2", Inv),
                Col5 = g.Where(x => x.PaymentMethod == PaymentMethods.Bank || x.PaymentMethod == PaymentMethods.Card).Sum(x => x.NetTotal).ToString("N2", Inv),
                Col6 = g.Sum(x => x.NetTotal).ToString("N2", Inv)
            }).ToList();

        return new ReportResult
        {
            Title = "تقرير مبيعات الكاشير",
            Headers = new() { "الكاشير", "الفواتير", "نقدي", "تحويل", "بنك/شبكة", "الإجمالي" },
            Rows = grouped,
            SummaryLine = string.Format(Inv, "عدد الكاشيرات: {0} | الإجمالي: {1:N2}", grouped.Count, invoices.Sum(i => i.NetTotal))
        };
    }

    private static ReportResult BuildTopProductsReport(AppDbContext db, DateTime start, DateTime end)
    {
        var items = db.InvoiceItems
            .Include(ii => ii.Invoice)
            .AsNoTracking()
            .Where(ii => ii.Invoice != null && ii.Invoice.InvoiceDate >= start && ii.Invoice.InvoiceDate < end && ii.Invoice.Status == InvoiceStatus.Completed)
            .ToList();

        var grouped = items
            .GroupBy(ii => new { ii.ProductCode, ii.ProductName, ii.CategoryName })
            .OrderByDescending(g => g.Sum(x => x.Quantity))
            .Select(g => new ReportRow
            {
                Col1 = g.Key.ProductCode,
                Col2 = g.Key.ProductName,
                Col3 = g.Key.CategoryName,
                Col4 = g.Sum(x => x.Quantity).ToString("N0", Inv),
                Col5 = g.Average(x => x.UnitPrice).ToString("N2", Inv),
                Col6 = g.Sum(x => x.LineTotal).ToString("N2", Inv)
            }).ToList();

        return new ReportResult
        {
            Title = "تقرير الأصناف الأكثر مبيعًا",
            Headers = new() { "الكود", "الوجبة", "التصنيف", "الكمية المباعة", "متوسط السعر", "إجمالي المبيعات" },
            Rows = grouped,
            SummaryLine = string.Format(Inv, "إجمالي الكميات المباعة: {0:N0}", items.Sum(i => i.Quantity))
        };
    }

    private static ReportResult BuildExpensesReport(AppDbContext db, DateTime start, DateTime end)
    {
        var expenses = db.Expenses.AsNoTracking()
            .Where(e => e.ExpenseDate >= start && e.ExpenseDate < end)
            .OrderByDescending(e => e.ExpenseDate)
            .ToList();

        var rows = expenses.Select(e => new ReportRow
        {
            Col1 = e.ExpenseDate.ToString("dd/MM/yyyy", Inv),
            Col2 = e.Category,
            Col3 = e.Description,
            Col4 = e.UserName,
            Col5 = e.Amount.ToString("N2", Inv),
            Col6 = e.ExpenseId.ToString(Inv)
        }).ToList();

        return new ReportResult
        {
            Title = "تقرير المصروفات",
            Headers = new() { "التاريخ", "البند", "البيان", "المستخدم", "المبلغ", "رقم القيد" },
            Rows = rows,
            SummaryLine = string.Format(Inv, "إجمالي المصروفات: {0:N2}", expenses.Sum(e => e.Amount))
        };
    }

    private static ReportResult BuildProfitsReport(AppDbContext db, DateTime start, DateTime end)
    {
        var sales = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= start && i.InvoiceDate < end && i.Status == InvoiceStatus.Completed)
            .Select(i => i.NetTotal)
            .AsEnumerable()
            .Sum();
        var expenses = db.Expenses.AsNoTracking()
            .Where(e => e.ExpenseDate >= start && e.ExpenseDate < end)
            .Select(e => e.Amount)
            .AsEnumerable()
            .Sum();
        var purchases = db.Purchases.AsNoTracking()
            .Where(p => p.PurchaseDate >= start && p.PurchaseDate < end)
            .Select(p => p.TotalAmount)
            .AsEnumerable()
            .Sum();

        var netProfitAfterExpenses = sales - expenses;
        var netCashFlow = sales - expenses - purchases;

        var rows = new List<ReportRow>
        {
            new() { Col1 = "إجمالي صافي المبيعات", Col2 = start.ToString("dd/MM/yyyy", Inv), Col3 = end.AddDays(-1).ToString("dd/MM/yyyy", Inv), Col4 = "إيراد", Col5 = sales.ToString("N2", Inv), Col6 = "+" },
            new() { Col1 = "إجمالي المصروفات التشغيلية", Col2 = start.ToString("dd/MM/yyyy", Inv), Col3 = end.AddDays(-1).ToString("dd/MM/yyyy", Inv), Col4 = "مصروف", Col5 = expenses.ToString("N2", Inv), Col6 = "-" },
            new() { Col1 = "إجمالي المشتريات", Col2 = start.ToString("dd/MM/yyyy", Inv), Col3 = end.AddDays(-1).ToString("dd/MM/yyyy", Inv), Col4 = "مشتريات", Col5 = purchases.ToString("N2", Inv), Col6 = "-" },
            new() { Col1 = "صافي الدخل (المبيعات - المصروفات)", Col2 = "-", Col3 = "-", Col4 = "ربح تشغيلي", Col5 = netProfitAfterExpenses.ToString("N2", Inv), Col6 = netProfitAfterExpenses >= 0 ? "ربح" : "عجز" },
            new() { Col1 = "صافي التدفق بعد المشتريات", Col2 = "-", Col3 = "-", Col4 = "صافي نهائي", Col5 = netCashFlow.ToString("N2", Inv), Col6 = netCashFlow >= 0 ? "فائض" : "عجز" }
        };

        return new ReportResult
        {
            Title = "تقرير الأرباح",
            Headers = new() { "البند", "من تاريخ", "إلى تاريخ", "التصنيف", "المبلغ", "الحالة" },
            Rows = rows,
            SummaryLine = string.Format(Inv, "صافي الدخل التشغيلي: {0:N2} | الصافي بعد المشتريات: {1:N2}", netProfitAfterExpenses, netCashFlow)
        };
    }

    private static ReportResult BuildPaymentMethodsReport(AppDbContext db, DateTime start, DateTime end)
    {
        var invoices = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= start && i.InvoiceDate < end && i.Status == InvoiceStatus.Completed)
            .ToList();

        var totalAll = invoices.Sum(i => i.NetTotal);
        var rows = invoices
            .GroupBy(i => i.PaymentMethod)
            .Select(g =>
            {
                var sum = g.Sum(x => x.NetTotal);
                var pct = totalAll > 0 ? (sum / totalAll * 100m) : 0m;
                return new ReportRow
                {
                    Col1 = g.Key,
                    Col2 = g.Count().ToString(Inv),
                    Col3 = sum.ToString("N2", Inv),
                    Col4 = string.Format(Inv, "{0:N1}%", pct),
                    Col5 = g.Average(x => x.NetTotal).ToString("N2", Inv),
                    Col6 = g.Max(x => x.NetTotal).ToString("N2", Inv)
                };
            }).ToList();

        return new ReportResult
        {
            Title = "تقرير طرق الدفع",
            Headers = new() { "طريقة الدفع", "عدد الفواتير", "الإجمالي", "النسبة", "متوسط الفاتورة", "أعلى فاتورة" },
            Rows = rows,
            SummaryLine = string.Format(Inv, "إجمالي المدفوعات: {0:N2}", totalAll)
        };
    }

    private static ReportResult BuildInventoryReport(AppDbContext db)
    {
        var products = db.Products.Include(p => p.Category).AsNoTracking().AsEnumerable().OrderBy(p => p.CurrentStock).ToList();
        var rows = products.Select(p => new ReportRow
        {
            Col1 = p.Code,
            Col2 = p.Name,
            Col3 = p.CategoryName,
            Col4 = p.Unit,
            Col5 = p.CurrentStock.ToString("N2", Inv),
            Col6 = p.IsLowStock ? string.Format(Inv, "منخفض (الحد {0:N0})", p.ReorderLevel) : "متوفر"
        }).ToList();

        return new ReportResult
        {
            Title = "تقرير المخزون",
            Headers = new() { "الكود", "الصنف", "التصنيف", "الوحدة", "الكمية الحالية", "الحالة" },
            Rows = rows,
            SummaryLine = string.Format(Inv, "إجمالي الأصناف: {0} | منخفض المخزون: {1}", products.Count, products.Count(p => p.IsLowStock))
        };
    }

    private static ReportResult BuildInvoicesReport(AppDbContext db, DateTime start, DateTime end)
    {
        var invoices = db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= start && i.InvoiceDate < end)
            .OrderByDescending(i => i.InvoiceDate)
            .ToList();

        var rows = invoices.Select(i => new ReportRow
        {
            Col1 = i.InvoiceNumber,
            Col2 = i.InvoiceDate.ToString("dd/MM/yyyy HH:mm", Inv),
            Col3 = i.CustomerName,
            Col4 = i.CashierName,
            Col5 = i.PaymentMethod,
            Col6 = i.NetTotal.ToString("N2", Inv)
        }).ToList();

        return new ReportResult
        {
            Title = "تقرير الفواتير",
            Headers = new() { "رقم الفاتورة", "التاريخ والوقت", "الزبون", "الكاشير", "الدفع", "الصافي" },
            Rows = rows,
            SummaryLine = string.Format(Inv, "عدد الفواتير: {0} | الإجمالي: {1:N2}", invoices.Count, invoices.Sum(i => i.NetTotal))
        };
    }
}
