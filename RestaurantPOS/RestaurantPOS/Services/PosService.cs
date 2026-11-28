using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class PosService
{
    private static readonly object InvoiceSaveSync = new();

    public List<Product> SearchActiveProducts(string query)
    {
        using var db = new AppDbContext();
        var q = (query ?? string.Empty).Trim();

        var baseQuery = db.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .Where(p => p.IsActive);

        if (string.IsNullOrWhiteSpace(q))
        {
            return baseQuery
                .OrderBy(p => p.Name)
                .Take(30)
                .ToList();
        }

        return baseQuery
            .Where(p => p.Name.Contains(q) || p.Code.Contains(q))
            .OrderByDescending(p => p.Name.StartsWith(q) || p.Code.StartsWith(q))
            .ThenBy(p => p.Name)
            .Take(25)
            .ToList();
    }

    public string GenerateNextInvoiceNumber()
    {
        using var db = new AppDbContext();
        var numbers = db.Invoices
            .AsNoTracking()
            .Select(i => i.InvoiceNumber)
            .ToList();

        int maxNo = 0;
        foreach (var n in numbers)
        {
            if (int.TryParse(n, out var parsed) && parsed > maxNo)
                maxNo = parsed;
        }

        int nextNo = Math.Max(maxNo + 1, numbers.Count + 1);
        return nextNo.ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }

    public (bool Success, string Message, Invoice? SavedInvoice) SaveInvoice(
        string invoiceNumber,
        string customerName,
        List<InvoiceItem> items,
        decimal invoiceDiscount,
        decimal taxAmount,
        decimal deliveryFee,
        string paymentMethod,
        decimal paidAmount,
        string? notes = null,
        string orderType = "محلي")
    {
        if (AppSession.CurrentUser == null)
            return (false, "يرجى تسجيل الدخول أولاً.", null);

        if (items == null || items.Count == 0)
            return (false, "لا توجد أصناف في الفاتورة.", null);

        lock (InvoiceSaveSync)
        {
            using var db = new AppDbContext();
            using var tx = db.Database.BeginTransaction();
            try
            {
                var finalInvoiceNo = invoiceNumber;
                if (string.IsNullOrWhiteSpace(finalInvoiceNo) || db.Invoices.Any(i => i.InvoiceNumber == finalInvoiceNo))
                    finalInvoiceNo = GenerateNextInvoiceNumber();

            var subTotal = items.Sum(i => i.LineTotal);
            var netTotal = Math.Max(0m, subTotal - invoiceDiscount + taxAmount + deliveryFee);
            var remaining = Math.Max(0m, netTotal - paidAmount);
            var change = Math.Max(0m, paidAmount - netTotal);

            var cleanCustomer = string.IsNullOrWhiteSpace(customerName) ? "زبون نقدي" : customerName.Trim();
            int? customerId = null;
            if (!string.IsNullOrWhiteSpace(customerName) && cleanCustomer != "زبون نقدي")
            {
                var existingCust = db.Customers.FirstOrDefault(c => c.Name == cleanCustomer);
                if (existingCust == null)
                {
                    existingCust = new Customer { Name = cleanCustomer, CreatedAt = DateTime.Now };
                    db.Customers.Add(existingCust);
                    db.SaveChanges();
                }
                customerId = existingCust.CustomerId;
            }

            var invoice = new Invoice
            {
                InvoiceNumber = finalInvoiceNo,
                InvoiceDate = DateTime.Now,
                SubTotal = subTotal,
                DiscountAmount = invoiceDiscount,
                TaxAmount = taxAmount,
                DeliveryFee = deliveryFee,
                NetTotal = netTotal,
                PaidAmount = paidAmount,
                RemainingAmount = remaining,
                ChangeAmount = change,
                PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? PaymentMethods.Cash : paymentMethod,
                OrderType = string.IsNullOrWhiteSpace(orderType) ? "محلي" : orderType.Trim(),
                Status = InvoiceStatus.Completed,
                CustomerId = customerId,
                CustomerName = cleanCustomer,
                UserId = AppSession.CurrentUser.UserId,
                CashierName = AppSession.CurrentUser.DisplayName,
                ShiftId = AppSession.ActiveShift?.ShiftId,
                Notes = notes,
                CreatedAt = DateTime.Now
            };

            db.Invoices.Add(invoice);
            db.SaveChanges();

            foreach (var item in items)
            {
                var product = db.Products.FirstOrDefault(p => p.ProductId == item.ProductId);
                if (product == null)
                    throw new InvalidOperationException($"الصنف {item.ProductName} غير موجود في قاعدة البيانات.");

                // Enforce authoritative price from database for cashiers
                var authoritativePrice = AppSession.IsAdmin ? item.UnitPrice : product.Price;
                var lineTotal = Math.Max(0m, (authoritativePrice * item.Quantity) - item.DiscountAmount);

                var dbItem = new InvoiceItem
                {
                    InvoiceId = invoice.InvoiceId,
                    ProductId = product.ProductId,
                    ProductCode = product.Code,
                    ProductName = product.Name,
                    CategoryName = item.CategoryName,
                    IconKey = MealIconHelper.ResolveIconKey(product.Name, item.CategoryName, item.IconKey ?? product.IconKey),
                    Unit = product.Unit,
                    Quantity = item.Quantity,
                    UnitPrice = authoritativePrice,
                    DiscountAmount = item.DiscountAmount,
                    TaxAmount = item.TaxAmount,
                    LineTotal = lineTotal
                };
                db.InvoiceItems.Add(dbItem);

                var stockBefore = product.CurrentStock;
                product.CurrentStock = Math.Max(0m, product.CurrentStock - item.Quantity);
                product.UpdatedAt = DateTime.Now;

                var invRecord = db.Inventory.FirstOrDefault(r => r.ProductId == product.ProductId);
                if (invRecord != null)
                {
                    invRecord.CurrentQuantity = product.CurrentStock;
                    invRecord.LastUpdated = DateTime.Now;
                }
                else
                {
                    db.Inventory.Add(new InventoryRecord
                    {
                        ProductId = product.ProductId,
                        CurrentQuantity = product.CurrentStock,
                        ReorderLevel = product.ReorderLevel,
                        Unit = product.Unit,
                        LastUpdated = DateTime.Now
                    });
                }

                db.InventoryTransactions.Add(new InventoryTransaction
                {
                    ProductId = product.ProductId,
                    ProductName = product.Name,
                    TransactionType = InventoryTransactionType.Sale,
                    QuantityChange = -item.Quantity,
                    StockBefore = stockBefore,
                    StockAfter = product.CurrentStock,
                    ReferenceType = "Invoice",
                    ReferenceId = invoice.InvoiceId,
                    Notes = $"فاتورة مبيعات رقم {invoice.InvoiceNumber}",
                    UserId = AppSession.CurrentUser.UserId,
                    CreatedAt = DateTime.Now
                });
            }

            db.Payments.Add(new Payment
            {
                InvoiceId = invoice.InvoiceId,
                Method = invoice.PaymentMethod,
                Amount = Math.Min(paidAmount, netTotal),
                PaidAt = DateTime.Now,
                UserId = AppSession.CurrentUser.UserId
            });

            db.SaveChanges();
            tx.Commit();

            AuditService.Log("حفظ فاتورة", "Invoice", invoice.InvoiceId,
                $"حفظ الفاتورة {invoice.InvoiceNumber} بقيمة {invoice.NetTotal:N2} ({invoice.PaymentMethod})");

            var fullInvoice = db.Invoices
                .Include(i => i.Items)
                .AsNoTracking()
                .First(i => i.InvoiceId == invoice.InvoiceId);

            return (true, "تم حفظ الفاتورة بنجاح.", fullInvoice);
        }
            catch (Exception ex)
            {
                tx.Rollback();
                return (false, $"حدث خطأ أثناء حفظ الفاتورة: {ex.Message}", null);
            }
        }
    }

    public List<Invoice> SearchInvoices(string query = "", DateTime? fromDate = null, DateTime? toDate = null)
    {
        using var db = new AppDbContext();
        var q = db.Invoices
            .Include(i => i.Items)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            q = q.Where(i => i.InvoiceNumber.Contains(term) ||
                             i.CustomerName.Contains(term) ||
                             i.CashierName.Contains(term));
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            q = q.Where(i => i.InvoiceDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date.AddDays(1);
            q = q.Where(i => i.InvoiceDate < end);
        }

        return q.OrderByDescending(i => i.InvoiceDate).Take(150).ToList();
    }

    public Invoice? GetInvoiceById(int invoiceId)
    {
        using var db = new AppDbContext();
        return db.Invoices
            .Include(i => i.Items)
            .AsNoTracking()
            .FirstOrDefault(i => i.InvoiceId == invoiceId);
    }
}
