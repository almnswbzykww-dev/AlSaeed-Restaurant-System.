using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using RestaurantPOS.Models;
using RestaurantPOS.Services;

namespace RestaurantPOS.Printing;

/// <summary>
/// Backwards-compatible facade routing all non-cashier A4 vouchers, ledgers, and account statements
/// through the unified vector DocumentTemplateService.
/// Sales Invoices remain untouched in ThermalReceiptService (58mm/80mm).
/// </summary>
public static class LargeVoucherPrintService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static FlowDocument CreateA4BaseDocument() => new()
    {
        FlowDirection = FlowDirection.RightToLeft,
        PageWidth = 793.7,
        PageHeight = 1122.5,
        ColumnWidth = 720,
        PagePadding = new Thickness(36),
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI, Tahoma"),
        FontSize = 12,
        Background = System.Windows.Media.Brushes.White
    };

    public static FlowDocument BuildAllExpensesA4Document(List<Expense> list, DateTime? from, DateTime? to)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string range = (from.HasValue || to.HasValue)
            ? $"من {(from?.ToString("yyyy/MM/dd", Inv) ?? "-")} إلى {(to?.ToString("yyyy/MM/dd", Inv) ?? "-")}"
            : "كل الفترات";

        var headers = new List<string> { "م", "التاريخ", "البند", "المستلم / الجهة", "البيان", "المبلغ", "المستخدم" };
        var rows = new List<List<string>>();
        for (int i = 0; i < list.Count; i++)
        {
            var ex = list[i];
            rows.Add(
            [
                (i + 1).ToString(Inv),
                ex.ExpenseDate.ToString("yyyy/MM/dd", Inv),
                ex.Category,
                string.IsNullOrWhiteSpace(ex.RecipientName) ? "-" : ex.RecipientName,
                string.IsNullOrWhiteSpace(ex.Description) ? "-" : ex.Description,
                MediaHelper.FormatAmount(ex.Amount, cur),
                ex.UserName
            ]);
        }

        var total = list.Sum(e => e.Amount);
        var req = DocumentTemplateService.CreateGeneralReportRequest(
            "كشف المصروفات",
            headers,
            rows,
            $"إجمالي المصروفات ({list.Count.ToString(Inv)} سند): {MediaHelper.FormatAmount(total, cur)}",
            range,
            $"EXP-ALL-{DateTime.Now:yyyyMMdd}");
        return DocumentTemplateService.BuildA4Document(req);
    }

    public static FlowDocument BuildExpenseCategoryA4Document(string category, List<Expense> list, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string rangeLabel = (fromDate.HasValue || toDate.HasValue)
            ? $"من {(fromDate?.ToString("yyyy/MM/dd", Inv) ?? "-")} إلى {(toDate?.ToString("yyyy/MM/dd", Inv) ?? "-")}"
            : "كل السجلات المحددة";

        var headers = new List<string> { "م", "التاريخ", "الشهر", "المستلم / الجهة", "البيان", "المبلغ", "المسجل" };
        var rows = new List<List<string>>();
        for (int i = 0; i < list.Count; i++)
        {
            var ex = list[i];
            rows.Add(
            [
                (i + 1).ToString(Inv),
                ex.ExpenseDate.ToString("yyyy/MM/dd", Inv),
                string.IsNullOrWhiteSpace(ex.BillingMonth) ? ex.ExpenseDate.ToString("yyyy-MM", Inv) : ex.BillingMonth,
                string.IsNullOrWhiteSpace(ex.RecipientName) ? "-" : ex.RecipientName,
                string.IsNullOrWhiteSpace(ex.Description) ? "-" : ex.Description,
                MediaHelper.FormatAmount(ex.Amount, cur),
                ex.UserName
            ]);
        }

        var total = list.Sum(e => e.Amount);
        var req = DocumentTemplateService.CreateGeneralReportRequest(
            $"كشف مصروفات بند: {category}",
            headers,
            rows,
            $"إجمالي «{category}» ({list.Count.ToString(Inv)} سند): {MediaHelper.FormatAmount(total, cur)}",
            rangeLabel,
            $"CAT-{DateTime.Now:yyyyMMdd}");
        return DocumentTemplateService.BuildA4Document(req);
    }

    public static FlowDocument BuildEmployeeVoucherA4Document(EmployeeTransaction tx)
        => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreateEmployeeVoucherRequest(tx));

    public static FlowDocument BuildExpenseVoucherA4Document(Expense ex)
        => DocumentTemplateService.BuildA4Document(DocumentTemplateService.CreateExpenseOrUtilityVoucherRequest(ex));

    public static FlowDocument BuildUnifiedExpensesReportA4Document(List<UnifiedExpenseRow> rowsList, DateTime? from, DateTime? to)
    {
        var cur = AppSession.CurrentSettings?.CurrencySymbol ?? string.Empty;
        string range = (from.HasValue || to.HasValue)
            ? $"من {(from?.ToString("yyyy/MM/dd", Inv) ?? "-")} إلى {(to?.ToString("yyyy/MM/dd", Inv) ?? "-")}"
            : "جميع التواريخ المسجلة";

        var headers = new List<string> { "رقم المعاملة", "التاريخ", "النوع", "الموظف/المستلم", "البيان", "المبلغ", "الدفع" };
        var rows = new List<List<string>>();
        foreach (var r in rowsList)
        {
            rows.Add(
            [
                r.TxNo,
                r.TransactionDate.ToString("yyyy/MM/dd", Inv),
                string.IsNullOrWhiteSpace(r.SubType) || r.SubType == r.Category ? r.Category : $"{r.Category} ({r.SubType})",
                r.RecipientOrEmployee,
                r.Description,
                MediaHelper.FormatAmount(r.Amount, cur),
                r.PaymentMethod
            ]);
        }

        var totalPaidOut = rowsList.Where(r => !(r.Kind == "Employee" && r.SubType == "خصم على الموظف")).Sum(r => r.Amount);
        var salaries = rowsList.Where(r => r.SubType == "صرف راتب").Sum(r => r.Amount);
        var advances = rowsList.Where(r => r.SubType == "سلفة على الراتب").Sum(r => r.Amount);
        var deductions = rowsList.Where(r => r.SubType == "خصم على الموظف").Sum(r => r.Amount);
        var bonuses = rowsList.Where(r => r.SubType == "صرف مكافأة").Sum(r => r.Amount);

        string summary =
            $"الإجمالي: {MediaHelper.FormatAmount(totalPaidOut, cur)}  |  " +
            $"الرواتب: {MediaHelper.FormatAmount(salaries, cur)}  |  " +
            $"السلف: {MediaHelper.FormatAmount(advances, cur)}  |  " +
            $"الخصومات: {MediaHelper.FormatAmount(deductions, cur)}  |  " +
            $"المكافآت: {MediaHelper.FormatAmount(bonuses, cur)}";

        var req = DocumentTemplateService.CreateGeneralReportRequest(
            "تقرير المصروفات والموظفين الشامل",
            headers,
            rows,
            summary,
            range,
            $"EXP-UNI-{DateTime.Now:yyyyMMdd}");
        return DocumentTemplateService.BuildA4Document(req);
    }

    public static FlowDocument BuildEmployeeStatementA4Document(
        string employeeName,
        List<EmployeeTransaction> txs,
        DateTime? from,
        DateTime? to)
        => DocumentTemplateService.BuildA4Document(
            DocumentTemplateService.CreateEmployeeStatementRequest(employeeName, txs, from, to));

    public static FlowDocument BuildCustomerStatementA4Document(
        CustomerSummaryDto customer,
        List<Invoice> invoices,
        DateTime? fromDate = null,
        DateTime? toDate = null)
        => DocumentTemplateService.BuildA4Document(
            DocumentTemplateService.CreateCustomerStatementRequest(customer, invoices, fromDate, toDate));
}
