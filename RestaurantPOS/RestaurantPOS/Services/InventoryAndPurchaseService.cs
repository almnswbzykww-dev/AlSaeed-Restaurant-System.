using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class UnifiedExpenseRow
{
    public string Kind { get; set; } = "Expense"; // "Expense" or "Employee"
    public string TxNo { get; set; } = string.Empty;
    public int? ExpenseId { get; set; }
    public int? EmployeeTransactionId { get; set; }
    public DateTime TransactionDate { get; set; }
    public string Category { get; set; } = string.Empty;
    public string SubType { get; set; } = string.Empty;
    public string RecipientOrEmployee { get; set; } = "-";
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "نقدي";
    public string BillingMonth { get; set; } = string.Empty;
    public string ReferenceNo { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Status { get; set; } = "مكتمل";
    public string VoucherKind { get; set; } = "سند صرف";
    public string PropertyType { get; set; } = string.Empty;
    public string DueDateText { get; set; } = string.Empty;
    public decimal? PreviousReading { get; set; }
    public decimal? CurrentReading { get; set; }
    public decimal? Consumption { get; set; }
    public decimal? TotalDue { get; set; }
    public decimal? RemainingAmount { get; set; }
    public bool IsEmployeeLinked => EmployeeTransactionId.HasValue;
    public Expense? RawExpense { get; set; }
    public EmployeeTransaction? RawEmployeeTransaction { get; set; }
}

public class InventoryAndPurchaseService
{
    public List<Category> GetCategories(bool includeInactive = false)
    {
        using var db = new AppDbContext();
        var q = db.Categories.AsNoTracking().AsQueryable();
        if (!includeInactive) q = q.Where(c => c.IsActive);
        return q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToList();
    }

    public (bool Success, string Message) AddCategory(string name)
    {
        if (!AppSession.IsAdmin) return (false, "هذه الصلاحية للمدير فقط.");
        if (string.IsNullOrWhiteSpace(name)) return (false, "أدخل اسم التصنيف.");

        using var db = new AppDbContext();
        var clean = name.Trim();
        if (db.Categories.Any(c => c.Name == clean))
            return (false, "التصنيف موجود بالفعل.");

        var nextOrder = (db.Categories.Max(c => (int?)c.DisplayOrder) ?? 0) + 1;
        var cat = new Category { Name = clean, DisplayOrder = nextOrder, IsActive = true };
        db.Categories.Add(cat);
        db.SaveChanges();
        AuditService.Log("إضافة تصنيف", "Category", cat.CategoryId, $"إضافة التصنيف: {clean}");
        return (true, "تم إضافة التصنيف بنجاح.");
    }

    public List<Product> GetProducts(bool includeInactive = true, string search = "", int? categoryId = null)
    {
        using var db = new AppDbContext();
        var q = db.Products.Include(p => p.Category).AsNoTracking().AsQueryable();
        if (!includeInactive) q = q.Where(p => p.IsActive);
        if (categoryId.HasValue && categoryId.Value > 0) q = q.Where(p => p.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(p => p.Name.Contains(term) || p.Code.Contains(term));
        }
        return q.OrderBy(p => p.Code).ToList();
    }

    public string GenerateNextProductCode()
    {
        using var db = new AppDbContext();
        var count = db.Products.Count() + 1;
        string code;
        do
        {
            code = $"IT{count:D4}";
            count++;
        } while (db.Products.Any(p => p.Code == code));
        return code;
    }

    public (bool Success, string Message) SaveProduct(Product model)
    {
        if (!AppSession.IsAdmin) return (false, "تعديل أو إضافة الأصناف متاح للمدير فقط.");
        if (string.IsNullOrWhiteSpace(model.Code) || string.IsNullOrWhiteSpace(model.Name))
            return (false, "يرجى إدخال كود الصنف واسم الوجبة.");
        if (model.Price < 0) return (false, "السعر غير صالح.");

        using var db = new AppDbContext();
        if (model.ProductId == 0)
        {
            if (db.Products.Any(p => p.Code == model.Code.Trim()))
                return (false, "كود الصنف مستخدم مسبقًا.");

            var catName = db.Categories.Where(c => c.CategoryId == model.CategoryId).Select(c => c.Name).FirstOrDefault();
            var resolvedIconKey = MealIconHelper.ResolveIconKey(model.Name, catName, model.IconKey);

            var entity = new Product
            {
                Code = model.Code.Trim(),
                Name = model.Name.Trim(),
                CategoryId = model.CategoryId,
                Price = model.Price,
                Unit = string.IsNullOrWhiteSpace(model.Unit) ? "وجبة" : model.Unit.Trim(),
                TaxRate = model.TaxRate,
                IsActive = model.IsActive,
                ImagePath = model.ImagePath,
                IconKey = resolvedIconKey,
                CurrentStock = model.CurrentStock,
                ReorderLevel = model.ReorderLevel,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            db.Products.Add(entity);
            db.SaveChanges();
            db.Inventory.Add(new InventoryRecord
            {
                ProductId = entity.ProductId,
                CurrentQuantity = entity.CurrentStock,
                ReorderLevel = entity.ReorderLevel,
                Unit = entity.Unit,
                LastUpdated = DateTime.Now
            });
            db.SaveChanges();
            AuditService.Log("إضافة صنف", "Product", entity.ProductId, $"إضافة {entity.Code} - {entity.Name} بسعر {entity.Price:N2}");
            return (true, "تم إضافة الصنف بنجاح.");
        }
        else
        {
            var existing = db.Products.FirstOrDefault(p => p.ProductId == model.ProductId);
            if (existing == null) return (false, "الصنف غير موجود.");
            if (db.Products.Any(p => p.Code == model.Code.Trim() && p.ProductId != model.ProductId))
                return (false, "كود الصنف مستخدم لصنف آخر.");

            var catName = db.Categories.Where(c => c.CategoryId == model.CategoryId).Select(c => c.Name).FirstOrDefault();
            var resolvedIconKey = MealIconHelper.ResolveIconKey(model.Name, catName, model.IconKey);

            var oldPrice = existing.Price;
            existing.Code = model.Code.Trim();
            existing.Name = model.Name.Trim();
            existing.CategoryId = model.CategoryId;
            existing.Price = model.Price;
            existing.Unit = string.IsNullOrWhiteSpace(model.Unit) ? "وجبة" : model.Unit.Trim();
            existing.TaxRate = model.TaxRate;
            existing.IsActive = model.IsActive;
            existing.ImagePath = model.ImagePath;
            existing.IconKey = resolvedIconKey;
            existing.ReorderLevel = model.ReorderLevel;
            existing.UpdatedAt = DateTime.Now;

            var invRec = db.Inventory.FirstOrDefault(r => r.ProductId == existing.ProductId);
            if (invRec != null)
            {
                invRec.ReorderLevel = existing.ReorderLevel;
                invRec.Unit = existing.Unit;
                invRec.LastUpdated = DateTime.Now;
            }
            db.SaveChanges();

            AuditService.Log("تعديل صنف", "Product", existing.ProductId,
                $"تعديل {existing.Code} - {existing.Name} (السعر: {oldPrice:N2} -> {existing.Price:N2})");
            return (true, "تم تحديث الصنف بنجاح.");
        }
    }

    public (bool Success, string Message) ToggleProductActive(int productId)
    {
        if (!AppSession.IsAdmin) return (false, "هذه الصلاحية للمدير فقط.");
        using var db = new AppDbContext();
        var product = db.Products.FirstOrDefault(p => p.ProductId == productId);
        if (product == null) return (false, "الصنف غير موجود.");

        // Soft Delete / Status Toggle (never hard-delete products referenced in invoices)
        product.IsActive = !product.IsActive;
        product.UpdatedAt = DateTime.Now;
        db.SaveChanges();

        var stateText = product.IsActive ? "تفعيل" : "إيقاف";
        AuditService.Log($"{stateText} صنف", "Product", product.ProductId, $"{stateText} الصنف {product.Code} - {product.Name}");
        return (true, $"تم {stateText} الصنف بنجاح.");
    }

    public (bool Success, string Message) UpdateProductPrice(int productId, decimal newPrice)
    {
        if (!AppSession.IsAdmin) return (false, "تعديل الأسعار متاح للمدير فقط.");
        if (newPrice < 0) return (false, "السعر الجديد غير صالح.");

        using var db = new AppDbContext();
        var product = db.Products.FirstOrDefault(p => p.ProductId == productId);
        if (product == null) return (false, "الصنف غير موجود.");

        var oldPrice = product.Price;
        product.Price = newPrice;
        product.UpdatedAt = DateTime.Now;
        db.SaveChanges();

        AuditService.Log("تغيير سعر صنف", "Product", product.ProductId,
            $"تغيير سعر {product.Code} - {product.Name}: {oldPrice:N2} -> {newPrice:N2}");
        return (true, $"تم تحديث سعر «{product.Name}» إلى {newPrice:N2} بنجاح.");
    }

    public (bool Success, string Message) AdjustStock(int productId, decimal newQuantity, string notes)
    {
        if (!AppSession.IsAdmin) return (false, "تعديل المخزون متاح للمدير فقط.");
        if (newQuantity < 0) return (false, "الكمية لا يمكن أن تكون سالبة.");

        using var db = new AppDbContext();
        var product = db.Products.FirstOrDefault(p => p.ProductId == productId);
        if (product == null) return (false, "الصنف غير موجود.");

        var before = product.CurrentStock;
        var diff = newQuantity - before;
        product.CurrentStock = newQuantity;
        product.UpdatedAt = DateTime.Now;

        var invRec = db.Inventory.FirstOrDefault(r => r.ProductId == product.ProductId);
        if (invRec != null)
        {
            invRec.CurrentQuantity = newQuantity;
            invRec.LastUpdated = DateTime.Now;
        }
        else
        {
            db.Inventory.Add(new InventoryRecord
            {
                ProductId = product.ProductId,
                CurrentQuantity = newQuantity,
                ReorderLevel = product.ReorderLevel,
                Unit = product.Unit,
                LastUpdated = DateTime.Now
            });
        }

        db.InventoryTransactions.Add(new InventoryTransaction
        {
            ProductId = product.ProductId,
            ProductName = product.Name,
            TransactionType = InventoryTransactionType.Adjustment,
            QuantityChange = diff,
            StockBefore = before,
            StockAfter = newQuantity,
            ReferenceType = "ManualAdjustment",
            Notes = string.IsNullOrWhiteSpace(notes) ? "تعديل جرد يدوي" : notes.Trim(),
            UserId = AppSession.CurrentUser?.UserId ?? 1,
            CreatedAt = DateTime.Now
        });

        db.SaveChanges();
        AuditService.Log("تعديل مخزون", "Product", product.ProductId, $"جرد {product.Name}: {before:N2} -> {newQuantity:N2}");
        return (true, "تم تحديث رصيد المخزون بنجاح.");
    }

    public (bool Success, string Message) AddInventoryItem(
        string name,
        string categoryName,
        decimal quantity,
        string unit,
        decimal reorderLevel,
        decimal price)
    {
        if (!AppSession.IsAdmin) return (false, "إضافة المخزون متاحة لمدير النظام فقط.");
        var cleanName = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanName))
            return (false, "يرجى إدخال اسم صنف المخزون.");
        if (quantity < 0)
            return (false, "الكمية لا يمكن أن تكون سالبة.");
        if (price < 0)
            return (false, "السعر لا يمكن أن يكون سالبًا.");

        using var db = new AppDbContext();
        if (db.Products.Any(p => p.Name == cleanName && p.IsActive))
            return (false, "يوجد صنف مخزون نشط بنفس الاسم مسبقًا.");

        var catClean = string.IsNullOrWhiteSpace(categoryName) ? "عام" : categoryName.Trim();
        var cat = db.Categories.FirstOrDefault(c => c.Name == catClean);
        if (cat == null)
        {
            var nextOrder = (db.Categories.Max(c => (int?)c.DisplayOrder) ?? 0) + 1;
            cat = new Category { Name = catClean, DisplayOrder = nextOrder, IsActive = true };
            db.Categories.Add(cat);
            db.SaveChanges();
        }

        var code = GenerateNextProductCode();
        var cleanUnit = string.IsNullOrWhiteSpace(unit) ? "قطعة" : unit.Trim();

        var entity = new Product
        {
            Code = code,
            Name = cleanName,
            CategoryId = cat.CategoryId,
            Price = price,
            Unit = cleanUnit,
            TaxRate = 0m,
            IsActive = true,
            IconKey = MealIconHelper.ResolveIconKey(cleanName, cat.Name),
            CurrentStock = quantity,
            ReorderLevel = Math.Max(0m, reorderLevel),
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };
        db.Products.Add(entity);
        db.SaveChanges();

        db.Inventory.Add(new InventoryRecord
        {
            ProductId = entity.ProductId,
            CurrentQuantity = quantity,
            ReorderLevel = Math.Max(0m, reorderLevel),
            Unit = cleanUnit,
            LastUpdated = DateTime.Now
        });

        db.InventoryTransactions.Add(new InventoryTransaction
        {
            ProductId = entity.ProductId,
            ProductName = entity.Name,
            TransactionType = InventoryTransactionType.Adjustment,
            QuantityChange = quantity,
            StockBefore = 0m,
            StockAfter = quantity,
            ReferenceType = "InitialStock",
            Notes = "إضافة مخزون جديد",
            UserId = AppSession.CurrentUser?.UserId ?? 1,
            CreatedAt = DateTime.Now
        });

        db.SaveChanges();
        AuditService.Log("إضافة مخزون جديد", "Product", entity.ProductId, $"إضافة {entity.Name} بكمية {quantity:0.##} {cleanUnit}");
        return (true, $"تم إضافة «{entity.Name}» إلى المخزون بنجاح.");
    }

    public (bool Success, string Message) DeleteInventoryItem(int productId)
    {
        if (!AppSession.IsAdmin) return (false, "حذف المخزون متاح لمدير النظام فقط.");

        using var db = new AppDbContext();
        var product = db.Products.FirstOrDefault(p => p.ProductId == productId);
        if (product == null) return (false, "الصنف غير موجود في المخزون.");

        var itemName = product.Name;
        bool hasReferences = db.InvoiceItems.Any(i => i.ProductId == productId)
            || db.PurchaseItems.Any(i => i.ProductId == productId);

        if (hasReferences)
        {
            product.IsActive = false;
            product.CurrentStock = 0m;
            product.UpdatedAt = DateTime.Now;
            var invRec = db.Inventory.FirstOrDefault(r => r.ProductId == productId);
            if (invRec != null)
            {
                invRec.CurrentQuantity = 0m;
                invRec.LastUpdated = DateTime.Now;
            }
            db.SaveChanges();
            AuditService.Log("حذف مخزون", "Product", productId, $"إزالة الصنف من المخزون النشط (مرتبط بفواتير سابقة): {itemName}");
            return (true, $"تم حذف «{itemName}» من قائمة المخزون بنجاح.");
        }

        var invRecords = db.Inventory.Where(r => r.ProductId == productId).ToList();
        if (invRecords.Count > 0) db.Inventory.RemoveRange(invRecords);

        var txs = db.InventoryTransactions.Where(t => t.ProductId == productId).ToList();
        if (txs.Count > 0) db.InventoryTransactions.RemoveRange(txs);

        db.Products.Remove(product);
        db.SaveChanges();

        AuditService.Log("حذف مخزون", "Product", productId, $"حذف نهائي لصنف المخزون: {itemName}");
        return (true, $"تم حذف «{itemName}» من المخزون بنجاح.");
    }

    public List<InventoryTransaction> GetInventoryTransactions()
    {
        using var db = new AppDbContext();
        return db.InventoryTransactions.AsNoTracking().OrderByDescending(t => t.CreatedAt).Take(200).ToList();
    }

    // Suppliers & Purchases
    public List<Supplier> GetSuppliers()
    {
        using var db = new AppDbContext();
        return db.Suppliers.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name).ToList();
    }

    public (bool Success, string Message) SaveSupplier(Supplier supplier)
    {
        if (string.IsNullOrWhiteSpace(supplier.Name)) return (false, "أدخل اسم المورد.");
        using var db = new AppDbContext();
        if (supplier.SupplierId == 0)
        {
            supplier.CreatedAt = DateTime.Now;
            db.Suppliers.Add(supplier);
            db.SaveChanges();
            AuditService.Log("إضافة مورد", "Supplier", supplier.SupplierId, $"إضافة المورد {supplier.Name}");
        }
        else
        {
            var existing = db.Suppliers.FirstOrDefault(s => s.SupplierId == supplier.SupplierId);
            if (existing == null) return (false, "المورد غير موجود.");
            existing.Name = supplier.Name.Trim();
            existing.Phone = supplier.Phone;
            existing.Address = supplier.Address;
            existing.Notes = supplier.Notes;
            existing.IsActive = supplier.IsActive;
            db.SaveChanges();
        }
        return (true, "تم حفظ بيانات المورد بنجاح.");
    }

    public List<Purchase> GetPurchases()
    {
        using var db = new AppDbContext();
        return db.Purchases.Include(p => p.Items).AsNoTracking().OrderByDescending(p => p.PurchaseDate).Take(150).ToList();
    }

    public List<Purchase> GetSupplierPurchases(int supplierId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        using var db = new AppDbContext();
        var q = db.Purchases.Include(p => p.Items).AsNoTracking().Where(p => p.SupplierId == supplierId);
        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            q = q.Where(p => p.PurchaseDate >= start);
        }
        if (toDate.HasValue)
        {
            var end = toDate.Value.Date.AddDays(1);
            q = q.Where(p => p.PurchaseDate < end);
        }
        return q.OrderBy(p => p.PurchaseDate).ToList();
    }

    public List<Purchase> GetCompanyPurchases(string companyName, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var clean = companyName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(clean)) return new List<Purchase>();

        using var db = new AppDbContext();
        var q = db.Purchases.Include(p => p.Items).AsNoTracking()
            .Where(p => p.SupplierName != null && p.SupplierName.Contains(clean));
        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            q = q.Where(p => p.PurchaseDate >= start);
        }
        if (toDate.HasValue)
        {
            var end = toDate.Value.Date.AddDays(1);
            q = q.Where(p => p.PurchaseDate < end);
        }
        return q.OrderBy(p => p.PurchaseDate).ToList();
    }

    public (bool Success, string Message, Purchase? SavedPurchase) SavePurchase(string supplierName, string invoiceNumber, DateTime purchaseDate, List<PurchaseItem> items, decimal paidAmount, string? notes)
    {
        var cleanSupplier = supplierName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanSupplier))
            return (false, "يرجى كتابة اسم الشركة / المورد.", null);
        if (items.Count == 0)
            return (false, "أضف صنفًا واحدًا على الأقل في فاتورة المشتريات.", null);

        using var db = new AppDbContext();
        using var tx = db.Database.BeginTransaction();
        try
        {
            var supplier = db.Suppliers.FirstOrDefault(s => s.Name == cleanSupplier);
            if (supplier == null)
            {
                supplier = new Supplier
                {
                    Name = cleanSupplier,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                db.Suppliers.Add(supplier);
                db.SaveChanges();
            }

            var total = items.Sum(i => i.Quantity * i.UnitCost);
            var remaining = Math.Max(0m, total - paidAmount);

            var purchase = new Purchase
            {
                InvoiceNumber = string.IsNullOrWhiteSpace(invoiceNumber) ? $"PUR-{DateTime.Now:yyyyMMddHHmm}" : invoiceNumber.Trim(),
                SupplierId = supplier.SupplierId,
                SupplierName = supplier.Name,
                PurchaseDate = purchaseDate,
                TotalAmount = total,
                PaidAmount = paidAmount,
                RemainingAmount = remaining,
                Notes = notes,
                UserId = AppSession.CurrentUser?.UserId ?? 1,
                UserName = AppSession.CurrentCashierName,
                CreatedAt = DateTime.Now
            };
            db.Purchases.Add(purchase);
            db.SaveChanges();

            foreach (var item in items)
            {
                var lineTotal = item.Quantity * item.UnitCost;
                db.PurchaseItems.Add(new PurchaseItem
                {
                    PurchaseId = purchase.PurchaseId,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitCost = item.UnitCost,
                    LineTotal = lineTotal
                });

                if (item.ProductId.HasValue)
                {
                    var prod = db.Products.FirstOrDefault(p => p.ProductId == item.ProductId.Value);
                    if (prod != null)
                    {
                        var before = prod.CurrentStock;
                        prod.CurrentStock += item.Quantity;
                        prod.UpdatedAt = DateTime.Now;

                        var invRec = db.Inventory.FirstOrDefault(r => r.ProductId == prod.ProductId);
                        if (invRec != null)
                        {
                            invRec.CurrentQuantity = prod.CurrentStock;
                            invRec.LastUpdated = DateTime.Now;
                        }
                        else
                        {
                            db.Inventory.Add(new InventoryRecord
                            {
                                ProductId = prod.ProductId,
                                CurrentQuantity = prod.CurrentStock,
                                ReorderLevel = prod.ReorderLevel,
                                Unit = prod.Unit,
                                LastUpdated = DateTime.Now
                            });
                        }

                        db.InventoryTransactions.Add(new InventoryTransaction
                        {
                            ProductId = prod.ProductId,
                            ProductName = prod.Name,
                            TransactionType = InventoryTransactionType.Purchase,
                            QuantityChange = item.Quantity,
                            StockBefore = before,
                            StockAfter = prod.CurrentStock,
                            ReferenceType = "Purchase",
                            ReferenceId = purchase.PurchaseId,
                            Notes = $"مشتريات فاتورة رقم {purchase.InvoiceNumber}",
                            UserId = AppSession.CurrentUser?.UserId ?? 1,
                            CreatedAt = DateTime.Now
                        });
                    }
                }
            }

            supplier.Balance += remaining;
            db.SaveChanges();
            tx.Commit();

            var fullPurchase = db.Purchases
                .Include(p => p.Items)
                .AsNoTracking()
                .First(p => p.PurchaseId == purchase.PurchaseId);

            AuditService.Log("حفظ فاتورة مشتريات", "Purchase", purchase.PurchaseId,
                $"مشتريات من {supplier.Name} بقيمة {total.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}");
            return (true, "تم حفظ فاتورة المشتريات وتحديث المخزون بنجاح.", fullPurchase);
        }
        catch (Exception ex)
        {
            tx.Rollback();
            return (false, $"خطأ أثناء حفظ المشتريات: {ex.Message}", null);
        }
    }

    // Expenses & Unified Employees Ledger
    public List<Expense> GetExpenses(DateTime? fromDate = null, DateTime? toDate = null)
    {
        using var db = new AppDbContext();
        var q = db.Expenses.AsNoTracking().AsQueryable();
        if (fromDate.HasValue) q = q.Where(e => e.ExpenseDate >= fromDate.Value.Date);
        if (toDate.HasValue) q = q.Where(e => e.ExpenseDate < toDate.Value.Date.AddDays(1));
        return q.OrderByDescending(e => e.ExpenseDate).Take(300).ToList();
    }

    public List<Expense> GetExpensesByCategory(string category)
    {
        using var db = new AppDbContext();
        var clean = category?.Trim() ?? string.Empty;
        return db.Expenses.AsNoTracking()
            .Where(e => e.Category == clean)
            .OrderByDescending(e => e.ExpenseDate)
            .ToList();
    }

    public List<UnifiedExpenseRow> GetUnifiedExpenseLedger(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        string? category = null,
        string? paymentMethod = null,
        string? search = null)
    {
        using var db = new AppDbContext();
        var expenses = db.Expenses.AsNoTracking().OrderByDescending(e => e.ExpenseDate).Take(500).ToList();
        var empTxs = db.EmployeeTransactions.AsNoTracking().OrderByDescending(t => t.TransactionDate).Take(500).ToList();
        var empById = empTxs.ToDictionary(t => t.EmployeeTransactionId);
        var linkedEmpIds = new HashSet<int>();
        var linkedExpenseIds = new HashSet<int>(empTxs.Where(t => t.LinkedExpenseId.HasValue).Select(t => t.LinkedExpenseId!.Value));

        var rows = new List<UnifiedExpenseRow>();
        foreach (var ex in expenses)
        {
            EmployeeTransaction? linkedEmp = null;
            if (ex.LinkedEmpTxId.HasValue && empById.TryGetValue(ex.LinkedEmpTxId.Value, out var empMatch))
            {
                linkedEmp = empMatch;
                linkedEmpIds.Add(empMatch.EmployeeTransactionId);
            }
            else
            {
                var rev = empTxs.FirstOrDefault(t => t.LinkedExpenseId == ex.ExpenseId);
                if (rev != null)
                {
                    linkedEmp = rev;
                    linkedEmpIds.Add(rev.EmployeeTransactionId);
                }
            }

            rows.Add(new UnifiedExpenseRow
            {
                Kind = linkedEmp != null ? "Employee" : "Expense",
                TxNo = linkedEmp != null
                    ? $"EMP-{linkedEmp.EmployeeTransactionId.ToString("D5", CultureInfo.InvariantCulture)}"
                    : $"EXP-{ex.ExpenseId.ToString("D5", CultureInfo.InvariantCulture)}",
                ExpenseId = ex.ExpenseId,
                EmployeeTransactionId = linkedEmp?.EmployeeTransactionId,
                TransactionDate = ex.ExpenseDate,
                Category = ex.Category,
                SubType = linkedEmp != null ? linkedEmp.TransactionType : (string.IsNullOrWhiteSpace(ex.SubType) ? ex.Category : ex.SubType),
                RecipientOrEmployee = linkedEmp != null ? linkedEmp.EmployeeName : (string.IsNullOrWhiteSpace(ex.RecipientName) ? "-" : ex.RecipientName),
                Description = string.IsNullOrWhiteSpace(ex.Description) ? "-" : ex.Description,
                Amount = ex.Amount,
                PaymentMethod = string.IsNullOrWhiteSpace(ex.PaymentMethod) ? (linkedEmp?.PaymentMethod ?? "نقدي") : ex.PaymentMethod,
                BillingMonth = string.IsNullOrWhiteSpace(ex.BillingMonth) ? ex.ExpenseDate.ToString("yyyy-MM", CultureInfo.InvariantCulture) : ex.BillingMonth,
                ReferenceNo = ex.ReferenceNo ?? string.Empty,
                UserName = ex.UserName,
                Status = string.IsNullOrWhiteSpace(ex.Status) ? "مكتمل" : ex.Status,
                VoucherKind = string.IsNullOrWhiteSpace(ex.VoucherKind) ? "سند صرف" : ex.VoucherKind,
                PropertyType = ex.PropertyType ?? string.Empty,
                DueDateText = ex.DueDateText ?? string.Empty,
                PreviousReading = ex.PreviousReading,
                CurrentReading = ex.CurrentReading,
                Consumption = ex.Consumption,
                TotalDue = ex.TotalDue,
                RemainingAmount = ex.RemainingAmount,
                RawExpense = ex,
                RawEmployeeTransaction = linkedEmp
            });
        }

        foreach (var tx in empTxs)
        {
            if (linkedEmpIds.Contains(tx.EmployeeTransactionId)) continue;
            if (tx.LinkedExpenseId.HasValue && linkedExpenseIds.Contains(tx.LinkedExpenseId.Value) && expenses.Any(e => e.ExpenseId == tx.LinkedExpenseId.Value))
                continue;

            rows.Add(new UnifiedExpenseRow
            {
                Kind = "Employee",
                TxNo = $"EMP-{tx.EmployeeTransactionId.ToString("D5", CultureInfo.InvariantCulture)}",
                ExpenseId = tx.LinkedExpenseId,
                EmployeeTransactionId = tx.EmployeeTransactionId,
                TransactionDate = tx.TransactionDate,
                Category = "رواتب",
                SubType = tx.TransactionType,
                RecipientOrEmployee = tx.EmployeeName,
                Description = string.IsNullOrWhiteSpace(tx.Notes) ? tx.TransactionType : tx.Notes,
                Amount = tx.Amount,
                PaymentMethod = string.IsNullOrWhiteSpace(tx.PaymentMethod)
                    ? (tx.TransactionType == "خصم على الموظف" ? "خصم إداري" : "نقدي")
                    : tx.PaymentMethod,
                BillingMonth = string.IsNullOrWhiteSpace(tx.BillingMonth) ? tx.TransactionDate.ToString("yyyy-MM", CultureInfo.InvariantCulture) : tx.BillingMonth,
                ReferenceNo = string.Empty,
                UserName = tx.CreatedBy,
                Status = string.IsNullOrWhiteSpace(tx.Status) ? (tx.TransactionType == "خصم على الموظف" ? "مخصوم" : "مكتمل") : tx.Status,
                RawEmployeeTransaction = tx
            });
        }

        var filtered = rows.AsEnumerable();
        if (fromDate.HasValue) filtered = filtered.Where(r => r.TransactionDate.Date >= fromDate.Value.Date);
        if (toDate.HasValue) filtered = filtered.Where(r => r.TransactionDate.Date <= toDate.Value.Date);
        if (!string.IsNullOrWhiteSpace(category) && category is not ("الكل" or "كل التصنيفات"))
            filtered = filtered.Where(r => string.Equals(r.Category, category.Trim(), StringComparison.Ordinal));
        if (!string.IsNullOrWhiteSpace(paymentMethod) && paymentMethod is not ("الكل" or "كل طرق الدفع"))
            filtered = filtered.Where(r => string.Equals(r.PaymentMethod, paymentMethod.Trim(), StringComparison.Ordinal));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(r =>
                r.TxNo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.Category.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.SubType.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.RecipientOrEmployee.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.UserName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                r.ReferenceNo.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return filtered
            .OrderByDescending(r => r.TransactionDate)
            .ThenByDescending(r => r.ExpenseId ?? r.EmployeeTransactionId ?? 0)
            .ToList();
    }

    public (bool Success, string Message) AddExpense(string category, decimal amount, string description, DateTime expenseDate)
    {
        var res = AddExpenseDetailed(category, amount, description, expenseDate, string.Empty, "نقدي", string.Empty, string.Empty, string.Empty);
        return (res.Success, res.Message);
    }

    public (bool Success, string Message, Expense? SavedExpense) AddExpenseDetailed(
        string category,
        decimal amount,
        string description,
        DateTime expenseDate,
        string recipientName,
        string paymentMethod,
        string billingMonth,
        string referenceNo,
        string subType,
        string voucherKind = "سند صرف",
        string propertyType = "",
        string dueDateText = "",
        decimal? previousReading = null,
        decimal? currentReading = null,
        decimal? consumption = null,
        decimal? totalDue = null,
        decimal? remainingAmount = null)
    {
        if (amount <= 0 || amount > 100000000m)
            return (false, "يجب أن يكون مبلغ السند منطقياً وأكبر من صفر.", null);

        var catClean = string.IsNullOrWhiteSpace(category) ? "أخرى" : category.Trim();
        var recipClean = recipientName?.Trim() ?? string.Empty;
        var refClean = MediaHelper.NormalizeDigits(referenceNo).Trim();
        var monthClean = string.IsNullOrWhiteSpace(billingMonth)
            ? expenseDate.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : MediaHelper.NormalizeDigits(billingMonth).Trim();
        var payClean = string.IsNullOrWhiteSpace(paymentMethod) ? "نقدي" : paymentMethod.Trim();
        var subClean = string.IsNullOrWhiteSpace(subType) ? catClean : subType.Trim();
        var kindClean = string.IsNullOrWhiteSpace(voucherKind) ? "سند صرف" : voucherKind.Trim();

        if (catClean == "إيجار" && string.IsNullOrWhiteSpace(recipClean))
            return (false, "يرجى إدخال اسم المؤجر / العقار.", null);
        if ((catClean == "كهرباء" || catClean == "ماء") && string.IsNullOrWhiteSpace(recipClean) && string.IsNullOrWhiteSpace(refClean))
            return (false, "يرجى إدخال الجهة / الموفر أو رقم العداد.", null);

        decimal? calcConsumption = consumption;
        if (!calcConsumption.HasValue && previousReading.HasValue && currentReading.HasValue && currentReading.Value >= previousReading.Value)
            calcConsumption = currentReading.Value - previousReading.Value;

        decimal? calcRemaining = remainingAmount;
        if (!calcRemaining.HasValue && totalDue.HasValue && totalDue.Value > 0m)
            calcRemaining = Math.Max(0m, totalDue.Value - amount);

        using var db = new AppDbContext();
        var expense = new Expense
        {
            Category = catClean,
            Amount = amount,
            Description = description?.Trim() ?? string.Empty,
            ExpenseDate = expenseDate,
            RecipientName = recipClean,
            PaymentMethod = payClean,
            BillingMonth = monthClean,
            ReferenceNo = refClean,
            SubType = subClean,
            VoucherKind = kindClean,
            PropertyType = propertyType?.Trim() ?? string.Empty,
            DueDateText = MediaHelper.NormalizeDigits(dueDateText).Trim(),
            PreviousReading = previousReading,
            CurrentReading = currentReading,
            Consumption = calcConsumption,
            TotalDue = totalDue,
            RemainingAmount = calcRemaining,
            Status = "مكتمل",
            UserId = AppSession.CurrentUser?.UserId ?? 1,
            UserName = AppSession.CurrentCashierName,
            ShiftId = AppSession.ActiveShift?.ShiftId,
            CreatedAt = DateTime.Now
        };
        db.Expenses.Add(expense);
        db.SaveChanges();
        AuditService.Log(kindClean == "سند قبض" ? "إضافة سند قبض" : "إضافة مصروف", "Expense", expense.ExpenseId,
            $"{kindClean} | {expense.Category}: {expense.Amount.ToString("N2", CultureInfo.InvariantCulture)} - {expense.Description}");
        return (true, $"تم تسجيل {kindClean} بنجاح.", expense);
    }

    public (bool Success, string Message, Expense? UpdatedExpense) UpdateExpense(
        int expenseId,
        string category,
        decimal amount,
        string description,
        DateTime expenseDate,
        string recipientName,
        string paymentMethod,
        string billingMonth,
        string referenceNo,
        string subType,
        string? voucherKind = null,
        string? propertyType = null,
        string? dueDateText = null,
        decimal? previousReading = null,
        decimal? currentReading = null,
        decimal? consumption = null,
        decimal? totalDue = null,
        decimal? remainingAmount = null)
    {
        if (amount <= 0 || amount > 100000000m)
            return (false, "يجب أن يكون مبلغ السند منطقياً وأكبر من صفر.", null);

        using var db = new AppDbContext();
        var existing = db.Expenses.FirstOrDefault(e => e.ExpenseId == expenseId);
        if (existing == null) return (false, "سجل المصروف غير موجود.", null);

        existing.Category = string.IsNullOrWhiteSpace(category) ? existing.Category : category.Trim();
        existing.Amount = amount;
        existing.Description = description?.Trim() ?? string.Empty;
        existing.ExpenseDate = expenseDate;
        existing.RecipientName = recipientName?.Trim() ?? string.Empty;
        existing.PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "نقدي" : paymentMethod.Trim();
        existing.BillingMonth = string.IsNullOrWhiteSpace(billingMonth)
            ? expenseDate.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : MediaHelper.NormalizeDigits(billingMonth).Trim();
        existing.ReferenceNo = MediaHelper.NormalizeDigits(referenceNo).Trim();
        existing.SubType = string.IsNullOrWhiteSpace(subType) ? existing.Category : subType.Trim();
        if (!string.IsNullOrWhiteSpace(voucherKind))
            existing.VoucherKind = voucherKind.Trim();
        if (propertyType != null)
            existing.PropertyType = propertyType.Trim();
        if (dueDateText != null)
            existing.DueDateText = MediaHelper.NormalizeDigits(dueDateText).Trim();
        existing.PreviousReading = previousReading;
        existing.CurrentReading = currentReading;
        existing.Consumption = consumption ?? (previousReading.HasValue && currentReading.HasValue && currentReading.Value >= previousReading.Value
            ? currentReading.Value - previousReading.Value
            : null);
        existing.TotalDue = totalDue;
        existing.RemainingAmount = remainingAmount ?? (totalDue.HasValue && totalDue.Value > 0m ? Math.Max(0m, totalDue.Value - amount) : null);
        existing.Status = "معدل";
        db.SaveChanges();

        AuditService.Log("تعديل سند/مصروف", "Expense", existing.ExpenseId,
            $"{existing.VoucherKind} | {existing.Category}: {existing.Amount.ToString("N2", CultureInfo.InvariantCulture)} - {existing.Description}");
        return (true, "تم تعديل السند بنجاح.", existing);
    }

    public (bool Success, string Message) DeleteExpense(int expenseId)
    {
        using var db = new AppDbContext();
        var existing = db.Expenses.FirstOrDefault(e => e.ExpenseId == expenseId);
        if (existing == null) return (false, "سجل المصروف غير موجود.");

        string affectedEmp = string.Empty;
        if (existing.LinkedEmpTxId.HasValue)
        {
            var empTx = db.EmployeeTransactions.FirstOrDefault(t => t.EmployeeTransactionId == existing.LinkedEmpTxId.Value);
            if (empTx != null)
            {
                affectedEmp = empTx.EmployeeName;
                db.EmployeeTransactions.Remove(empTx);
            }
        }

        db.Expenses.Remove(existing);
        db.SaveChanges();

        if (!string.IsNullOrWhiteSpace(affectedEmp))
        {
            RecalculateEmployeeLedger(db, affectedEmp);
        }

        AuditService.Log("حذف مصروف", "Expense", expenseId, $"حذف مصروف {existing.Category} بقيمة {existing.Amount.ToString("N2", CultureInfo.InvariantCulture)}");
        return (true, "تم حذف المصروف وتحديث الإجماليات بنجاح.");
    }

    // Employee Advances, Deductions, Bonuses & Agreed Salary
    public List<string> GetKnownEmployeeNames()
    {
        using var db = new AppDbContext();
        var fromTx = db.EmployeeTransactions.AsNoTracking().Select(t => t.EmployeeName).Distinct().ToList();
        var fromUsers = db.Users.AsNoTracking().Where(u => u.IsActive).Select(u => u.DisplayName).Distinct().ToList();
        return fromTx.Concat(fromUsers)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct()
            .OrderBy(n => n)
            .ToList();
    }

    public List<EmployeeTransaction> GetEmployeeTransactions(string? employeeName = null)
    {
        using var db = new AppDbContext();
        var q = db.EmployeeTransactions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(employeeName))
        {
            var clean = employeeName.Trim();
            q = q.Where(t => t.EmployeeName == clean);
        }
        return q.OrderByDescending(t => t.TransactionDate).ThenByDescending(t => t.EmployeeTransactionId).Take(300).ToList();
    }

    public (decimal AgreedSalary, decimal TotalAdvances, decimal TotalDeductions, decimal TotalBonuses, decimal TotalPaid, decimal NetBalance, string BalanceStatus) GetEmployeeSummary(
        string employeeName,
        decimal? overrideAgreedSalary = null,
        int? excludeTxId = null)
    {
        var clean = employeeName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(clean))
        {
            decimal s = Math.Max(0m, overrideAgreedSalary ?? 0m);
            return (s, 0m, 0m, 0m, 0m, s, "دائن");
        }

        using var db = new AppDbContext();
        var history = db.EmployeeTransactions.AsNoTracking()
            .Where(t => t.EmployeeName == clean && (!excludeTxId.HasValue || t.EmployeeTransactionId != excludeTxId.Value))
            .OrderByDescending(t => t.EmployeeTransactionId)
            .ToList();

        decimal agreed = overrideAgreedSalary.HasValue && overrideAgreedSalary.Value > 0
            ? overrideAgreedSalary.Value
            : (history.FirstOrDefault()?.AgreedSalary ?? 0m);

        decimal advances = history.Where(t => t.TransactionType == "سلفة على الراتب").Sum(t => t.Amount);
        decimal deductions = history.Where(t => t.TransactionType == "خصم على الموظف").Sum(t => t.Amount);
        decimal bonuses = history.Where(t => t.TransactionType == "صرف مكافأة").Sum(t => t.Amount);
        decimal paidAll = history.Where(t => t.TransactionType is "صرف راتب" or "مصروف موظف").Sum(t => t.Amount);

        decimal net = agreed + bonuses - advances - deductions - paidAll;
        string status = net >= 0m ? "دائن" : "مدين";
        return (agreed, advances, deductions, bonuses, paidAll, net, status);
    }

    private static void RecalculateEmployeeLedger(AppDbContext db, string employeeName)
    {
        var clean = employeeName.Trim();
        if (string.IsNullOrWhiteSpace(clean)) return;

        var chrono = db.EmployeeTransactions
            .Where(t => t.EmployeeName == clean)
            .OrderBy(t => t.TransactionDate)
            .ThenBy(t => t.EmployeeTransactionId)
            .ToList();

        decimal adv = 0m, ded = 0m, bon = 0m, paid = 0m;
        foreach (var tx in chrono)
        {
            if (tx.TransactionType == "سلفة على الراتب") adv += tx.Amount;
            else if (tx.TransactionType == "خصم على الموظف") ded += tx.Amount;
            else if (tx.TransactionType == "صرف مكافأة") bon += tx.Amount;
            else if (tx.TransactionType is "صرف راتب" or "مصروف موظف") paid += tx.Amount;

            tx.TotalAdvances = adv;
            tx.TotalDeductions = ded;
            tx.TotalBonuses = bon;
            tx.NetBalance = tx.AgreedSalary + bon - adv - ded - paid;
            tx.BalanceStatus = tx.NetBalance >= 0m ? "دائن" : "مدين";
        }
        db.SaveChanges();
    }

    public (bool Success, string Message, EmployeeTransaction? SavedTransaction) AddEmployeeTransaction(
        string employeeName,
        decimal agreedSalary,
        string txType,
        decimal amount,
        string notes,
        DateTime txDate,
        string billingMonth = "",
        string paymentMethod = "نقدي")
    {
        var cleanName = employeeName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanName))
            return (false, "يرجى إدخال اسم الموظف.", null);
        if (agreedSalary <= 0 || agreedSalary > 100000000m)
            return (false, "يرجى تحديد الراتب المتفق عليه بشكل صحيح وأكبر من صفر.", null);
        if (amount <= 0 || amount > 100000000m)
            return (false, "يرجى إدخال مبلغ الحركة بشكل صحيح وأكبر من صفر.", null);

        var monthClean = string.IsNullOrWhiteSpace(billingMonth)
            ? txDate.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : MediaHelper.NormalizeDigits(billingMonth).Trim();
        var payClean = txType == "خصم على الموظف"
            ? "خصم إداري"
            : (string.IsNullOrWhiteSpace(paymentMethod) ? "نقدي" : paymentMethod.Trim());

        using var db = new AppDbContext();
        var entity = new EmployeeTransaction
        {
            EmployeeName = cleanName,
            AgreedSalary = agreedSalary,
            TransactionType = txType,
            Amount = amount,
            BillingMonth = monthClean,
            PaymentMethod = payClean,
            Status = txType == "خصم على الموظف" ? "مخصوم" : "مكتمل",
            Notes = string.IsNullOrWhiteSpace(notes) ? $"{txType} للموظف {cleanName}" : notes.Trim(),
            TransactionDate = txDate,
            CreatedBy = AppSession.CurrentCashierName
        };

        db.EmployeeTransactions.Add(entity);
        db.SaveChanges();

        if (txType is "سلفة على الراتب" or "صرف مكافأة" or "صرف راتب" or "مصروف موظف")
        {
            var linkedExp = new Expense
            {
                Category = "رواتب",
                SubType = txType,
                RecipientName = cleanName,
                PaymentMethod = payClean,
                BillingMonth = monthClean,
                LinkedEmpTxId = entity.EmployeeTransactionId,
                Status = "مكتمل",
                Amount = amount,
                Description = $"{txType} - {cleanName}: {entity.Notes}",
                ExpenseDate = txDate,
                UserId = AppSession.CurrentUser?.UserId ?? 1,
                UserName = AppSession.CurrentCashierName,
                ShiftId = AppSession.ActiveShift?.ShiftId,
                CreatedAt = DateTime.Now
            };
            db.Expenses.Add(linkedExp);
            db.SaveChanges();
            entity.LinkedExpenseId = linkedExp.ExpenseId;
            db.SaveChanges();
        }

        RecalculateEmployeeLedger(db, cleanName);
        var refreshed = db.EmployeeTransactions.AsNoTracking().First(t => t.EmployeeTransactionId == entity.EmployeeTransactionId);

        AuditService.Log("حركة مالية لموظف", "EmployeeTransaction", entity.EmployeeTransactionId,
            $"{cleanName} | {txType}: {amount.ToString("N2", CultureInfo.InvariantCulture)} | الباقي: {refreshed.NetBalance.ToString("N2", CultureInfo.InvariantCulture)} ({refreshed.BalanceStatus})");
        return (true, $"تم حفظ سند {txType} للموظف «{cleanName}» بنجاح.", refreshed);
    }

    public (bool Success, string Message, EmployeeTransaction? UpdatedTransaction) UpdateEmployeeTransaction(
        int txId,
        string employeeName,
        decimal agreedSalary,
        string txType,
        decimal amount,
        string notes,
        DateTime txDate,
        string billingMonth,
        string paymentMethod)
    {
        var cleanName = employeeName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cleanName))
            return (false, "يرجى إدخال اسم الموظف.", null);
        if (agreedSalary <= 0 || agreedSalary > 100000000m)
            return (false, "يرجى تحديد الراتب المتفق عليه أكبر من صفر.", null);
        if (amount <= 0 || amount > 100000000m)
            return (false, "يرجى إدخال مبلغ الحركة أكبر من صفر.", null);

        using var db = new AppDbContext();
        var existing = db.EmployeeTransactions.FirstOrDefault(t => t.EmployeeTransactionId == txId);
        if (existing == null) return (false, "سند الموظف غير موجود.", null);

        string oldName = existing.EmployeeName;
        var monthClean = string.IsNullOrWhiteSpace(billingMonth)
            ? txDate.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : MediaHelper.NormalizeDigits(billingMonth).Trim();
        var payClean = txType == "خصم على الموظف"
            ? "خصم إداري"
            : (string.IsNullOrWhiteSpace(paymentMethod) ? "نقدي" : paymentMethod.Trim());

        existing.EmployeeName = cleanName;
        existing.AgreedSalary = agreedSalary;
        existing.TransactionType = txType;
        existing.Amount = amount;
        existing.BillingMonth = monthClean;
        existing.PaymentMethod = payClean;
        existing.Status = "معدل";
        existing.Notes = string.IsNullOrWhiteSpace(notes) ? $"{txType} للموظف {cleanName}" : notes.Trim();
        existing.TransactionDate = txDate;

        var linkedExp = existing.LinkedExpenseId.HasValue
            ? db.Expenses.FirstOrDefault(e => e.ExpenseId == existing.LinkedExpenseId.Value)
            : db.Expenses.FirstOrDefault(e => e.LinkedEmpTxId == existing.EmployeeTransactionId);

        if (txType is "سلفة على الراتب" or "صرف مكافأة" or "صرف راتب" or "مصروف موظف")
        {
            if (linkedExp != null)
            {
                linkedExp.Category = "رواتب";
                linkedExp.SubType = txType;
                linkedExp.RecipientName = cleanName;
                linkedExp.PaymentMethod = payClean;
                linkedExp.BillingMonth = monthClean;
                linkedExp.Amount = amount;
                linkedExp.Description = $"{txType} - {cleanName}: {existing.Notes}";
                linkedExp.ExpenseDate = txDate;
                linkedExp.Status = "معدل";
                linkedExp.LinkedEmpTxId = existing.EmployeeTransactionId;
            }
            else
            {
                linkedExp = new Expense
                {
                    Category = "رواتب",
                    SubType = txType,
                    RecipientName = cleanName,
                    PaymentMethod = payClean,
                    BillingMonth = monthClean,
                    LinkedEmpTxId = existing.EmployeeTransactionId,
                    Status = "معدل",
                    Amount = amount,
                    Description = $"{txType} - {cleanName}: {existing.Notes}",
                    ExpenseDate = txDate,
                    UserId = AppSession.CurrentUser?.UserId ?? 1,
                    UserName = AppSession.CurrentCashierName,
                    ShiftId = AppSession.ActiveShift?.ShiftId,
                    CreatedAt = DateTime.Now
                };
                db.Expenses.Add(linkedExp);
                db.SaveChanges();
                existing.LinkedExpenseId = linkedExp.ExpenseId;
            }
        }
        else if (linkedExp != null)
        {
            db.Expenses.Remove(linkedExp);
            existing.LinkedExpenseId = null;
        }

        db.SaveChanges();
        if (!string.Equals(oldName, cleanName, StringComparison.Ordinal))
            RecalculateEmployeeLedger(db, oldName);
        RecalculateEmployeeLedger(db, cleanName);

        var refreshed = db.EmployeeTransactions.AsNoTracking().First(t => t.EmployeeTransactionId == txId);
        AuditService.Log("تعديل حركة موظف", "EmployeeTransaction", txId,
            $"{cleanName} | {txType}: {amount.ToString("N2", CultureInfo.InvariantCulture)}");
        return (true, $"تم تحديث سند «{cleanName}» وإعادة احتساب الأرصدة.", refreshed);
    }

    public (bool Success, string Message) DeleteEmployeeTransaction(int txId)
    {
        using var db = new AppDbContext();
        var existing = db.EmployeeTransactions.FirstOrDefault(t => t.EmployeeTransactionId == txId);
        if (existing == null) return (false, "سند الموظف غير موجود.");

        string empName = existing.EmployeeName;
        var linkedExp = existing.LinkedExpenseId.HasValue
            ? db.Expenses.FirstOrDefault(e => e.ExpenseId == existing.LinkedExpenseId.Value)
            : db.Expenses.FirstOrDefault(e => e.LinkedEmpTxId == txId);
        if (linkedExp != null)
            db.Expenses.Remove(linkedExp);

        db.EmployeeTransactions.Remove(existing);
        db.SaveChanges();
        RecalculateEmployeeLedger(db, empName);

        AuditService.Log("حذف حركة موظف", "EmployeeTransaction", txId, $"حذف سند {empName} ({existing.TransactionType})");
        return (true, $"تم حذف سند «{empName}» وتحديث الإجماليات بنجاح.");
    }
}
