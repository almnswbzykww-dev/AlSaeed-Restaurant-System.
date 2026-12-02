using System.Windows;

namespace RestaurantPOS.Models;

public enum DocumentType
{
    CustomerStatement,
    EmployeeStatement,
    SupplierStatement,
    CompanyStatement,
    RentVoucher,
    ElectricityVoucher,
    WaterVoucher,
    ReceiptVoucher,
    PaymentVoucher,
    ExpenseVoucher,
    GeneralStatement
}

public sealed record DocumentFieldItem(
    string Key,
    string Label,
    string Value,
    bool Highlight = false,
    string? IconKind = null);

public sealed record DocumentColumnDef(
    string Header,
    double Width,
    TextAlignment Alignment = TextAlignment.Center,
    string? IconKind = null);

public sealed record DocumentRowDef(
    IReadOnlyList<string> Cells,
    bool IsHighlighted = false,
    int? AlertColumnIndex = null);

public sealed record DocumentTotalItem(
    string Label,
    string Value,
    bool IsGrandTotal = false);

public sealed class DocumentRenderRequest
{
    public DocumentType Type { get; set; } = DocumentType.GeneralStatement;
    public string DocumentTitle { get; set; } = "كشف حساب";
    public string SubtitleOverride { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public DateTime DocumentDate { get; set; } = DateTime.Now;
    public string PeriodText { get; set; } = string.Empty;
    public string StatusText { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public List<DocumentFieldItem> PartyFields { get; set; } = new();
    public List<DocumentFieldItem> DetailFields { get; set; } = new();
    public List<DocumentColumnDef> Columns { get; set; } = new();
    public List<DocumentRowDef> Rows { get; set; } = new();
    public List<DocumentTotalItem> Totals { get; set; } = new();
    public string Notes { get; set; } = string.Empty;
    public string RightSignatureLabel { get; set; } = "توقيع المستلم / الطرف";
    public string LeftSignatureLabel { get; set; } = "توقيع الإدارة / المحاسب";
    public string QrPayload { get; set; } = string.Empty;
}

public static class DocumentFieldCatalog
{
    public static readonly IReadOnlyList<(DocumentType Type, string ArabicName)> AllDocumentTypes =
    [
        (DocumentType.CustomerStatement, "كشف حساب عميل"),
        (DocumentType.EmployeeStatement, "كشف حساب موظف / راتب"),
        (DocumentType.SupplierStatement, "كشف حساب مورد"),
        (DocumentType.CompanyStatement, "كشف حساب شركة / مشتريات"),
        (DocumentType.RentVoucher, "سند إيجار"),
        (DocumentType.ElectricityVoucher, "سند كهرباء"),
        (DocumentType.WaterVoucher, "سند ماء"),
        (DocumentType.ReceiptVoucher, "سند قبض"),
        (DocumentType.PaymentVoucher, "سند صرف"),
        (DocumentType.ExpenseVoucher, "سند مصروف عام"),
        (DocumentType.GeneralStatement, "كشف / تقرير عام")
    ];

    public static string GetArabicName(DocumentType type) =>
        AllDocumentTypes.FirstOrDefault(x => x.Type == type).ArabicName ?? "كشف حساب";

    public static IReadOnlyList<(string Key, string Label)> GetConfigurableFields(DocumentType type) => type switch
    {
        DocumentType.CustomerStatement =>
        [
            ("PartyName", "اسم العميل"),
            ("Phone", "رقم الهاتف"),
            ("AccountNo", "رقم الحساب / المرجع"),
            ("Period", "الفترة الزمنية"),
            ("PreviousBalance", "الرصيد السابق"),
            ("TotalDebit", "إجمالي المبيعات / المدين"),
            ("TotalCredit", "إجمالي المدفوع / الدائن"),
            ("CurrentBalance", "الرصيد الحالي / المتبقي")
        ],
        DocumentType.EmployeeStatement =>
        [
            ("PartyName", "اسم الموظف"),
            ("AccountNo", "الرقم الوظيفي / السند"),
            ("Period", "الشهر / الفترة"),
            ("AgreedSalary", "الراتب المتفق عليه"),
            ("TotalAdvances", "إجمالي السلف"),
            ("TotalDeductions", "إجمالي الخصومات"),
            ("TotalBonuses", "إجمالي المكافآت"),
            ("TotalPaid", "المصروف / المسدد"),
            ("CurrentBalance", "الرصيد المتبقي")
        ],
        DocumentType.SupplierStatement =>
        [
            ("PartyName", "اسم المورد"),
            ("Phone", "رقم الهاتف"),
            ("AccountNo", "رقم الحساب / المورد"),
            ("Period", "الفترة الزمنية"),
            ("TotalDebit", "إجمالي الفواتير"),
            ("TotalCredit", "إجمالي المدفوعات"),
            ("CurrentBalance", "الرصيد المستحق")
        ],
        DocumentType.CompanyStatement =>
        [
            ("PartyName", "اسم الشركة"),
            ("AccountNo", "رقم الفاتورة / الحساب"),
            ("Period", "الفترة / التاريخ"),
            ("PaymentMethod", "حالة السداد / العملية"),
            ("TotalDebit", "إجمالي المشتريات"),
            ("TotalCredit", "إجمالي السداد"),
            ("CurrentBalance", "الرصيد المتبقي")
        ],
        DocumentType.RentVoucher =>
        [
            ("PartyName", "اسم المؤجر / المالك"),
            ("PropertyType", "نوع العقار / المحل"),
            ("ContractNo", "رقم العقد / المرجع"),
            ("Period", "الشهر / الفترة"),
            ("TotalDue", "مبلغ الإيجار الكلي"),
            ("DueDate", "تاريخ الاستحقاق"),
            ("PaidAmount", "المبلغ المدفوع"),
            ("RemainingAmount", "المتبقي"),
            ("PaymentMethod", "طريقة الدفع")
        ],
        DocumentType.ElectricityVoucher =>
        [
            ("PartyName", "الجهة / شركة الكهرباء"),
            ("MeterNo", "رقم العداد"),
            ("Period", "الشهر / الفترة"),
            ("PreviousReading", "القراءة السابقة"),
            ("CurrentReading", "القراءة الحالية"),
            ("Consumption", "كمية الاستهلاك"),
            ("TotalDue", "قيمة الفاتورة"),
            ("PaidAmount", "المبلغ المدفوع"),
            ("RemainingAmount", "المتبقي"),
            ("PaymentMethod", "طريقة الدفع")
        ],
        DocumentType.WaterVoucher =>
        [
            ("PartyName", "الجهة / مؤسسة المياه"),
            ("MeterNo", "رقم الاشتراك / العداد"),
            ("Period", "الشهر / الفترة"),
            ("PreviousReading", "القراءة السابقة"),
            ("CurrentReading", "القراءة الحالية"),
            ("Consumption", "كمية الاستهلاك"),
            ("TotalDue", "قيمة الفاتورة"),
            ("PaidAmount", "المبلغ المدفوع"),
            ("RemainingAmount", "المتبقي"),
            ("PaymentMethod", "طريقة الدفع")
        ],
        DocumentType.ReceiptVoucher =>
        [
            ("PartyName", "المستلم منه"),
            ("PaidAmount", "المبلغ المقبوض"),
            ("Reason", "سبب القبض / البيان"),
            ("PaymentMethod", "طريقة الاستلام"),
            ("Period", "الشهر / المرجع")
        ],
        DocumentType.PaymentVoucher =>
        [
            ("PartyName", "اسم المستفيد"),
            ("PaidAmount", "المبلغ المصروف"),
            ("Reason", "سبب الصرف / البند"),
            ("PaymentMethod", "طريقة الدفع"),
            ("Period", "الشهر / المرجع")
        ],
        DocumentType.ExpenseVoucher =>
        [
            ("Category", "تصنيف المصروف"),
            ("PartyName", "اسم المستلم / الجهة"),
            ("PaidAmount", "المبلغ المصروف"),
            ("PaymentMethod", "طريقة الدفع"),
            ("Period", "الشهر"),
            ("ContractNo", "رقم المرجع / العقد")
        ],
        _ =>
        [
            ("Period", "الفترة الزمنية"),
            ("RecordCount", "عدد السجلات"),
            ("Summary", "ملخص الإجماليات")
        ]
    };
}
