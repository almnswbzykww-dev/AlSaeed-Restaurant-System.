using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RestaurantPOS.Data;

namespace RestaurantPOS.Services;

public class BackupService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static BackupService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public string DefaultBackupDirectory
    {
        get
        {
            var custom = AppSession.CurrentSettings?.BackupDirectory;
            if (!string.IsNullOrWhiteSpace(custom)) return custom;
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SaeedRestaurant",
                "Backups");
        }
    }

    public (bool Success, string Message, string? FilePath) CreatePdfBackup(string? destinationPath = null)
    {
        try
        {
            var dir = string.IsNullOrWhiteSpace(destinationPath)
                ? DefaultBackupDirectory
                : Path.GetDirectoryName(destinationPath)!;

            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var targetPdf = string.IsNullOrWhiteSpace(destinationPath)
                ? Path.Combine(dir, $"AlSaeedPOS_Backup_{DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv)}.pdf")
                : destinationPath;

            using var db = new AppDbContext();
            var settings = db.Settings.AsNoTracking().FirstOrDefault() ?? AppSession.CurrentSettings;
            var products = db.Products.AsNoTracking().Include(p => p.Category).OrderBy(p => p.Code).ToList();
            var invoices = db.Invoices.AsNoTracking().OrderByDescending(i => i.InvoiceDate).Take(100).ToList();
            var expenses = db.Expenses.AsNoTracking().OrderByDescending(e => e.ExpenseDate).Take(50).ToList();
            var totalSales = db.Invoices.AsNoTracking().Select(i => i.NetTotal).AsEnumerable().Sum();
            var totalExpenses = db.Expenses.AsNoTracking().Select(e => e.Amount).AsEnumerable().Sum();

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Tahoma"));

                    page.Header().Column(col =>
                    {
                        col.Item().AlignRight().Text($"{settings.RestaurantName} — نسخة احتياطية شاملة (PDF)").Bold().FontSize(16).FontColor("#461D6B");
                        col.Item().AlignRight().Text($"تاريخ النسخة الاحتياطية: {DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss", Inv)} | الهاتف: {settings.Phone} | العنوان: {settings.Address}")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                        col.Item().PaddingTop(4).LineHorizontal(2).LineColor("#F2C94C");
                        col.Item().PaddingBottom(6).LineHorizontal(1.2f).LineColor("#5B2C83");
                    });

                    page.Content().PaddingVertical(8).Column(col =>
                    {
                        col.Spacing(10);

                        col.Item().AlignRight().Text($"ملخص النظام: عدد الأصناف ({products.Count.ToString(Inv)}) | إجمالي المبيعات ({MediaHelper.FormatAmount(totalSales, settings.CurrencySymbol)}) | إجمالي المصروفات ({MediaHelper.FormatAmount(totalExpenses, settings.CurrencySymbol)})")
                            .Bold().FontSize(11).FontColor("#461D6B");

                        col.Item().AlignRight().Text("قائمة الأصناف والمخزون:").Bold().FontSize(12).FontColor("#5B2C83");
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(1);
                                c.RelativeColumn(1);
                                c.RelativeColumn(1.2f);
                                c.RelativeColumn(2);
                                c.RelativeColumn(1);
                            });
                            table.Header(h =>
                            {
                                foreach (var title in new[] { "المخزون", "السعر", "التصنيف", "اسم الوجبة", "الكود" })
                                    h.Cell().Background("#5B2C83").Padding(5).AlignCenter().Text(title).Bold().FontColor(Colors.White).FontSize(9);
                            });
                            foreach (var p in products)
                            {
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(p.CurrentStock.ToString("0.##", Inv)).FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(p.Price.ToString("N2", Inv)).FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(p.Category?.Name ?? "-").FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(p.Name).FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(p.Code).FontSize(9);
                            }
                        });

                        col.Item().AlignRight().Text($"سجل آخر الفواتير ({invoices.Count}):").Bold().FontSize(12).FontColor("#5B2C83");
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(1);
                                c.RelativeColumn(1);
                                c.RelativeColumn(1.5f);
                                c.RelativeColumn(1.2f);
                                c.RelativeColumn(1.2f);
                            });
                            table.Header(h =>
                            {
                                foreach (var title in new[] { "الدفع", "الصافي", "الزبون", "التاريخ", "رقم الفاتورة" })
                                    h.Cell().Background("#5B2C83").Padding(5).AlignCenter().Text(title).Bold().FontColor(Colors.White).FontSize(9);
                            });
                            foreach (var inv in invoices)
                            {
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(inv.PaymentMethod).FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(inv.NetTotal.ToString("N2", Inv)).FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(inv.CustomerName).FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(inv.InvoiceDate.ToString("dd/MM/yyyy", Inv)).FontSize(9);
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignCenter().Text(inv.InvoiceNumber).FontSize(9);
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("صفحة ");
                        x.CurrentPageNumber();
                        x.Span(" من ");
                        x.TotalPages();
                    });
                });
            }).GeneratePdf(targetPdf);

            AuditService.Log("نسخ احتياطي PDF", "Database", null, $"تم حفظ النسخة الاحتياطية PDF في: {targetPdf}");
            return (true, $"تم حفظ ملف النسخة الاحتياطية PDF بنجاح:\n{targetPdf}", targetPdf);
        }
        catch (Exception ex)
        {
            return (false, $"فشل حفظ النسخة الاحتياطية PDF: {ex.Message}", null);
        }
    }

    public (bool Success, string Message, string? FilePath) CreateBackup(string? destinationPath = null)
    {
        try
        {
            var dir = string.IsNullOrWhiteSpace(destinationPath)
                ? DefaultBackupDirectory
                : Path.GetDirectoryName(destinationPath)!;

            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var targetFile = string.IsNullOrWhiteSpace(destinationPath)
                ? Path.Combine(dir, $"AlSaeedPOS_Backup_{DateTime.Now.ToString("yyyyMMdd_HHmmss", Inv)}.db")
                : destinationPath;

            using (var source = new SqliteConnection($"Data Source={AppDbContext.DatabaseFilePath}"))
            using (var destination = new SqliteConnection($"Data Source={targetFile}"))
            {
                source.Open();
                destination.Open();
                source.BackupDatabase(destination);
            }

            AuditService.Log("نسخ احتياطي", "Database", null, $"تم إنشاء نسخة احتياطية في: {targetFile}");
            return (true, $"تم حفظ النسخة الاحتياطية بنجاح:\n{targetFile}", targetFile);
        }
        catch (Exception ex)
        {
            return (false, $"فشل إنشاء النسخة الاحتياطية: {ex.Message}", null);
        }
    }

    public (bool Success, string Message) RestoreBackup(string backupFilePath)
    {
        if (!AppSession.IsAdmin)
            return (false, "استعادة النسخة الاحتياطية متاحة للمدير فقط.");

        if (string.IsNullOrWhiteSpace(backupFilePath) || !File.Exists(backupFilePath))
            return (false, "ملف النسخة الاحتياطية غير موجود.");

        try
        {
            SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            var dbPath = AppDbContext.DatabaseFilePath;
            var walPath = dbPath + "-wal";
            var shmPath = dbPath + "-shm";

            if (File.Exists(walPath)) File.Delete(walPath);
            if (File.Exists(shmPath)) File.Delete(shmPath);

            File.Copy(backupFilePath, dbPath, overwrite: true);

            DatabaseInitializer.Initialize();
            AuditService.Log("استعادة نسخة احتياطية", "Database", null, $"تمت الاستعادة من: {backupFilePath}");
            return (true, "تمت استعادة قاعدة البيانات بنجاح.");
        }
        catch (Exception ex)
        {
            return (false, $"فشل استعادة النسخة الاحتياطية: {ex.Message}");
        }
    }

    public (bool Success, string Message) ClearAllAddedData()
    {
        if (!AppSession.IsAdmin)
            return (false, "مسح البيانات المضافة مسبقاً متاح لمدير النظام فقط.");

        try
        {
            using var db = new AppDbContext();
            using var tx = db.Database.BeginTransaction();

            db.Database.ExecuteSqlRaw("DELETE FROM InvoiceItems;");
            db.Database.ExecuteSqlRaw("DELETE FROM Payments;");
            db.Database.ExecuteSqlRaw("DELETE FROM Invoices;");
            db.Database.ExecuteSqlRaw("DELETE FROM PurchaseItems;");
            db.Database.ExecuteSqlRaw("DELETE FROM Purchases;");
            db.Database.ExecuteSqlRaw("DELETE FROM InventoryTransactions;");
            db.Database.ExecuteSqlRaw("DELETE FROM Inventory;");
            db.Database.ExecuteSqlRaw("DELETE FROM Products;");
            db.Database.ExecuteSqlRaw("DELETE FROM Categories;");
            db.Database.ExecuteSqlRaw("DELETE FROM Expenses;");
            db.Database.ExecuteSqlRaw("DELETE FROM EmployeeTransactions;");
            db.Database.ExecuteSqlRaw("DELETE FROM CashierShifts;");
            db.Database.ExecuteSqlRaw("DELETE FROM Customers;");
            db.Database.ExecuteSqlRaw("DELETE FROM Suppliers;");
            db.Database.ExecuteSqlRaw("DELETE FROM AuditLogs;");

            db.Database.ExecuteSqlRaw("""
                DELETE FROM sqlite_sequence WHERE name IN (
                    'InvoiceItems','Payments','Invoices','PurchaseItems','Purchases',
                    'InventoryTransactions','Inventory','Products','Categories',
                    'Expenses','EmployeeTransactions','CashierShifts','Customers','Suppliers','AuditLogs'
                );
                """);

            DatabaseInitializer.SetSeedSuppressed(db);
            tx.Commit();

            AppSession.ActiveShift = null;
            AppSession.NotifyShiftChanged();

            AuditService.Log("مسح كل البيانات", "Database", null, "تم مسح كل البيانات المضافة مسبقاً للبدء بإدخال بيانات جديدة");
            return (true, "تم مسح كل البيانات المضافة مسبقاً بنجاح، والنظام جاهز لإدخال بياناتك الجديدة.");
        }
        catch (Exception ex)
        {
            return (false, $"تعذر مسح البيانات: {ex.Message}");
        }
    }
}
