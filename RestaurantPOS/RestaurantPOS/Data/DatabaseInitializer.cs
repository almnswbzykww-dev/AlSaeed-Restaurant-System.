using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Models;
using RestaurantPOS.Services;

namespace RestaurantPOS.Data;

public static class DatabaseInitializer
{
    public static void Initialize()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS AppMeta (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );
            """);
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS EmployeeTransactions (
                EmployeeTransactionId INTEGER PRIMARY KEY AUTOINCREMENT,
                EmployeeName TEXT NOT NULL,
                AgreedSalary REAL NOT NULL DEFAULT 0,
                TransactionType TEXT NOT NULL,
                Amount REAL NOT NULL DEFAULT 0,
                TotalAdvances REAL NOT NULL DEFAULT 0,
                TotalDeductions REAL NOT NULL DEFAULT 0,
                TotalBonuses REAL NOT NULL DEFAULT 0,
                NetBalance REAL NOT NULL DEFAULT 0,
                BalanceStatus TEXT NOT NULL DEFAULT 'دائن',
                Notes TEXT NOT NULL DEFAULT '',
                TransactionDate TEXT NOT NULL,
                CreatedBy TEXT NOT NULL DEFAULT ''
            );
            """);

        EnsureInvoicesOrderTypeColumn(db);
        EnsureSettingsMediaColumns(db);
        EnsureDocumentSettingsColumns(db);
        EnsureFoodIconColumns(db);
        EnsureExpenseAndEmployeeColumns(db);

        if (!db.Users.Any())
        {
            db.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = PasswordHasher.Hash("1234"),
                DisplayName = "مدير النظام",
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAt = DateTime.Now
            });
            db.SaveChanges();
        }

        if (!db.Settings.Any())
        {
            db.Settings.Add(new Setting
            {
                RestaurantName = "مطعم السعيد",
                Subtitle = "نظام الكاشير وإدارة المطعم",
                Address = "الشارع الرئيسي - بجانب المركز التجاري",
                Phone = "770000000",
                ReceiptFooter = "شكرًا لزيارتكم",
                CurrencySymbol = string.Empty,
                TaxEnabled = true,
                DefaultTaxRate = 15m,
                DeliveryFeeEnabled = false,
                DefaultDeliveryFee = 0m,
                PaperWidth = "80mm",
                AutoPrintOnSave = false
            });
            db.SaveChanges();
        }
        else
        {
            db.Database.ExecuteSqlRaw("UPDATE Settings SET CurrencySymbol = '' WHERE CurrencySymbol IN ('ر.ي', 'ريال');");
        }

        bool seedSuppressed = IsSeedSuppressed(db);
        if (!seedSuppressed)
        {
            if (!db.Categories.Any())
            {
                var categories = new List<Category>
                {
                    new() { Name = "وجبات", DisplayOrder = 1, IsActive = true },
                    new() { Name = "برجر", DisplayOrder = 2, IsActive = true },
                    new() { Name = "ساندوتشات", DisplayOrder = 3, IsActive = true },
                    new() { Name = "بيتزا", DisplayOrder = 4, IsActive = true },
                    new() { Name = "مشروبات", DisplayOrder = 5, IsActive = true },
                    new() { Name = "حلويات", DisplayOrder = 6, IsActive = true },
                    new() { Name = "إضافات", DisplayOrder = 7, IsActive = true }
                };
                db.Categories.AddRange(categories);
                db.SaveChanges();
            }

            if (!db.Products.Any())
            {
                var catMap = db.Categories.ToDictionary(c => c.Name, c => c.CategoryId);
                int Cat(string name) => catMap.TryGetValue(name, out var id) ? id : db.Categories.First().CategoryId;

                db.Products.AddRange(
                    new Product { Code = "IT0001", Name = "وجبة لحم", CategoryId = Cat("وجبات"), Price = 200m, Unit = "وجبة", IconKey = "meat", CurrentStock = 50, ReorderLevel = 10, IsActive = true },
                    new Product { Code = "IT0002", Name = "برجر لحم", CategoryId = Cat("برجر"), Price = 120m, Unit = "حبة", IconKey = "burger", CurrentStock = 60, ReorderLevel = 15, IsActive = true },
                    new Product { Code = "IT0003", Name = "برجر دجاج", CategoryId = Cat("برجر"), Price = 130m, Unit = "حبة", IconKey = "chicken", CurrentStock = 55, ReorderLevel = 15, IsActive = true },
                    new Product { Code = "IT0004", Name = "ساندوتشات", CategoryId = Cat("ساندوتشات"), Price = 500m, Unit = "طبق", IconKey = "sandwich", CurrentStock = 40, ReorderLevel = 10, IsActive = true },
                    new Product { Code = "IT0005", Name = "بيتزا ميني", CategoryId = Cat("بيتزا"), Price = 150m, Unit = "طبق", IconKey = "pizza", CurrentStock = 30, ReorderLevel = 8, IsActive = true },
                    new Product { Code = "IT0006", Name = "مشروبات", CategoryId = Cat("مشروبات"), Price = 100m, Unit = "كوب", IconKey = "drink", CurrentStock = 80, ReorderLevel = 15, IsActive = true },
                    new Product { Code = "IT0007", Name = "عصير برتقال طازج", CategoryId = Cat("مشروبات"), Price = 60m, Unit = "كوب", IconKey = "drink", CurrentStock = 80, ReorderLevel = 15, IsActive = true },
                    new Product { Code = "IT0008", Name = "كنافة بالقشطة", CategoryId = Cat("حلويات"), Price = 150m, Unit = "طبق", IconKey = "dessert", CurrentStock = 25, ReorderLevel = 5, IsActive = true }
                );
                db.SaveChanges();
            }

            if (!db.Inventory.Any() && db.Products.Any())
            {
                foreach (var p in db.Products.ToList())
                {
                    db.Inventory.Add(new InventoryRecord
                    {
                        ProductId = p.ProductId,
                        CurrentQuantity = p.CurrentStock,
                        ReorderLevel = p.ReorderLevel,
                        Unit = p.Unit,
                        LastUpdated = DateTime.Now
                    });
                }
                db.SaveChanges();
            }

            SetSeedSuppressed(db);
        }
    }

    private static bool IsSeedSuppressed(AppDbContext db)
    {
        try
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Value FROM AppMeta WHERE Key = 'SeedSuppressed' LIMIT 1;";
            var res = cmd.ExecuteScalar()?.ToString();
            return string.Equals(res, "1", StringComparison.Ordinal);
        }
        catch (Exception ex)
        {
            AppLogger.LogWarning("DatabaseInitializer.IsSeedSuppressed", "Failed to read AppMeta SeedSuppressed flag.", ex);
            return false;
        }
    }

    public static void SetSeedSuppressed(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("INSERT OR REPLACE INTO AppMeta (Key, Value) VALUES ('SeedSuppressed', '1');");
    }

    private static void EnsureInvoicesOrderTypeColumn(AppDbContext db)
    {
        try
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA table_info(Invoices);";
            bool hasOrderType = false;
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var colName = reader["name"]?.ToString();
                    if (string.Equals(colName, "OrderType", StringComparison.OrdinalIgnoreCase))
                    {
                        hasOrderType = true;
                        break;
                    }
                }
            }

            if (!hasOrderType)
            {
                db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN OrderType TEXT NOT NULL DEFAULT 'محلي';");
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("DatabaseInitializer.EnsureInvoicesOrderTypeColumn", ex);
        }
    }

    private static void EnsureSettingsMediaColumns(AppDbContext db)
    {
        try
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                conn.Open();

            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info(Settings);";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var colName = reader["name"]?.ToString();
                    if (!string.IsNullOrEmpty(colName))
                        cols.Add(colName);
                }
            }

            if (!cols.Contains("LogoBase64"))
                db.Database.ExecuteSqlRaw("ALTER TABLE Settings ADD COLUMN LogoBase64 TEXT;");
            if (!cols.Contains("HeroImageBase64"))
                db.Database.ExecuteSqlRaw("ALTER TABLE Settings ADD COLUMN HeroImageBase64 TEXT;");
            if (!cols.Contains("CashierPermissions"))
                db.Database.ExecuteSqlRaw("ALTER TABLE Settings ADD COLUMN CashierPermissions TEXT;");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("DatabaseInitializer.EnsureSettingsMediaColumns", ex);
        }
    }

    private static void EnsureFoodIconColumns(AppDbContext db)
    {
        EnsureColumnExists(db, "Products", "IconKey", "TEXT");
        EnsureColumnExists(db, "InvoiceItems", "IconKey", "TEXT");
    }

    private static void EnsureDocumentSettingsColumns(AppDbContext db)
    {
        EnsureColumnExists(db, "Settings", "DocumentTitle", "TEXT NOT NULL DEFAULT 'كشف حساب'");
        EnsureColumnExists(db, "Settings", "DocumentClosingPhrase", "TEXT NOT NULL DEFAULT 'شكراً لاختياركم — مع أطيب التحيات'");
        EnsureColumnExists(db, "Settings", "DocumentFooterText", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "Settings", "DocShowLogo", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowPhone", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowAddress", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowNotes", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowSignature", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowQrCode", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowDocumentNumber", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowDate", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocShowUsername", "INTEGER NOT NULL DEFAULT 1");
        EnsureColumnExists(db, "Settings", "DocFieldPreferences", "TEXT");
    }

    private static void EnsureExpenseAndEmployeeColumns(AppDbContext db)
    {
        EnsureColumnExists(db, "Expenses", "RecipientName", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "Expenses", "PaymentMethod", "TEXT NOT NULL DEFAULT 'نقدي'");
        EnsureColumnExists(db, "Expenses", "BillingMonth", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "Expenses", "ReferenceNo", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "Expenses", "SubType", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "Expenses", "LinkedEmpTxId", "INTEGER");
        EnsureColumnExists(db, "Expenses", "Status", "TEXT NOT NULL DEFAULT 'مكتمل'");
        EnsureColumnExists(db, "Expenses", "VoucherKind", "TEXT NOT NULL DEFAULT 'سند صرف'");
        EnsureColumnExists(db, "Expenses", "PropertyType", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "Expenses", "DueDateText", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "Expenses", "PreviousReading", "REAL");
        EnsureColumnExists(db, "Expenses", "CurrentReading", "REAL");
        EnsureColumnExists(db, "Expenses", "Consumption", "REAL");
        EnsureColumnExists(db, "Expenses", "TotalDue", "REAL");
        EnsureColumnExists(db, "Expenses", "RemainingAmount", "REAL");

        EnsureColumnExists(db, "EmployeeTransactions", "BillingMonth", "TEXT NOT NULL DEFAULT ''");
        EnsureColumnExists(db, "EmployeeTransactions", "PaymentMethod", "TEXT NOT NULL DEFAULT 'نقدي'");
        EnsureColumnExists(db, "EmployeeTransactions", "LinkedExpenseId", "INTEGER");
        EnsureColumnExists(db, "EmployeeTransactions", "Status", "TEXT NOT NULL DEFAULT 'مكتمل'");
    }

    private static void EnsureColumnExists(AppDbContext db, string tableName, string columnName, string columnDef)
    {
        try
        {
            if (!IsSafeIdentifier(tableName) || !IsSafeIdentifier(columnName) ||
                string.IsNullOrWhiteSpace(columnDef) || columnDef.Contains(';') || columnDef.Contains("--"))
            {
                return;
            }

            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"PRAGMA table_info([{tableName}]);";
            bool exists = false;
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (string.Equals(reader["name"]?.ToString(), columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
            }

            if (!exists)
            {
                using var alterCmd = conn.CreateCommand();
                alterCmd.CommandText = $"ALTER TABLE [{tableName}] ADD COLUMN [{columnName}] {columnDef};";
                alterCmd.ExecuteNonQuery();
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("DatabaseInitializer.EnsureColumnExists", ex, $"Table={tableName}, Column={columnName}");
        }
    }

    private static bool IsSafeIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (!(char.IsLetter(value[0]) || value[0] == '_')) return false;
        for (int i = 1; i < value.Length; i++)
        {
            char c = value[i];
            if (!(char.IsLetterOrDigit(c) || c == '_')) return false;
        }
        return true;
    }
}
