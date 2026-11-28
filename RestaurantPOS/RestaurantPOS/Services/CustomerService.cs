using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class CustomerSummaryDto
{
    public int CustomerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public decimal TotalSales { get; set; }
    public decimal TotalDebt { get; set; }
}

public class CustomerService
{
    public List<CustomerSummaryDto> SearchCustomers(string query = "")
    {
        using var db = new AppDbContext();
        var q = db.Customers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            q = q.Where(c => c.Name.Contains(term) || (c.Phone != null && c.Phone.Contains(term)));
        }

        var customers = q.OrderBy(c => c.Name).ToList();
        var invoices = db.Invoices.AsNoTracking()
            .Where(i => i.CustomerId != null && i.Status == InvoiceStatus.Completed)
            .ToList();

        return customers.Select(c =>
        {
            var custInvoices = invoices.Where(i => i.CustomerId == c.CustomerId).ToList();
            return new CustomerSummaryDto
            {
                CustomerId = c.CustomerId,
                Name = c.Name,
                Phone = c.Phone ?? string.Empty,
                Address = c.Address ?? string.Empty,
                InvoiceCount = custInvoices.Count,
                TotalSales = custInvoices.Sum(i => i.NetTotal),
                TotalDebt = custInvoices.Sum(i => i.RemainingAmount)
            };
        }).ToList();
    }

    public (bool Success, string Message) SaveCustomer(Customer model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            return (false, "يرجى إدخال اسم العميل.");

        using var db = new AppDbContext();
        if (model.CustomerId == 0)
        {
            var entity = new Customer
            {
                Name = model.Name.Trim(),
                Phone = model.Phone?.Trim(),
                Address = model.Address?.Trim(),
                Notes = model.Notes?.Trim(),
                CreatedAt = DateTime.Now
            };
            db.Customers.Add(entity);
            db.SaveChanges();
            AuditService.Log("إضافة عميل", "Customer", entity.CustomerId, $"إضافة العميل {entity.Name}");
            return (true, "تم إضافة العميل بنجاح.");
        }
        else
        {
            var existing = db.Customers.FirstOrDefault(c => c.CustomerId == model.CustomerId);
            if (existing == null) return (false, "العميل غير موجود.");
            existing.Name = model.Name.Trim();
            existing.Phone = model.Phone?.Trim();
            existing.Address = model.Address?.Trim();
            existing.Notes = model.Notes?.Trim();
            db.SaveChanges();
            AuditService.Log("تعديل عميل", "Customer", existing.CustomerId, $"تعديل بيانات العميل {existing.Name}");
            return (true, "تم تحديث بيانات العميل بنجاح.");
        }
    }

    public List<Invoice> GetCustomerInvoices(int customerId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        using var db = new AppDbContext();
        var q = db.Invoices
            .Include(i => i.Items)
            .AsNoTracking()
            .Where(i => i.CustomerId == customerId && i.Status == InvoiceStatus.Completed);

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

        return q.OrderByDescending(i => i.InvoiceDate).ToList();
    }
}
