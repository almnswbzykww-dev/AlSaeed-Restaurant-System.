using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class ShiftService
{
    public CashierShift? GetOpenShiftForUser(int userId)
    {
        using var db = new AppDbContext();
        return db.CashierShifts
            .AsNoTracking()
            .OrderByDescending(s => s.OpenedAt)
            .FirstOrDefault(s => s.UserId == userId && s.Status == ShiftStatus.Open);
    }

    public (bool Success, string Message, CashierShift? Shift) OpenShift(decimal openingBalance, string? notes = null)
    {
        if (AppSession.CurrentUser == null)
            return (false, "لا يوجد مستخدم مسجل.", null);

        using var db = new AppDbContext();
        var existing = db.CashierShifts.FirstOrDefault(s => s.UserId == AppSession.CurrentUser.UserId && s.Status == ShiftStatus.Open);
        if (existing != null)
        {
            AppSession.ActiveShift = existing;
            AppSession.NotifyShiftChanged();
            return (true, "الوردية مفتوحة بالفعل.", existing);
        }

        var shift = new CashierShift
        {
            UserId = AppSession.CurrentUser.UserId,
            CashierName = AppSession.CurrentUser.DisplayName,
            OpenedAt = DateTime.Now,
            OpeningBalance = openingBalance,
            Status = ShiftStatus.Open,
            Notes = notes
        };

        db.CashierShifts.Add(shift);
        db.SaveChanges();

        AppSession.ActiveShift = shift;
        AppSession.NotifyShiftChanged();
        var openTimeStr = AppSession.FormatArabicDateTime12H(shift.OpenedAt);
        AuditService.Log("فتح وردية", "CashierShift", shift.ShiftId,
            $"فتح وردية الكاشير {shift.CashierName} بتاريخ {openTimeStr} برصيد افتتاحي {openingBalance:N2}");
        return (true, $"تم فتح الوردية للكاشير «{shift.CashierName}» ({openTimeStr}).", shift);
    }

    public CashierShift? ComputeLiveShiftMetrics(int shiftId)
    {
        using var db = new AppDbContext();
        var shift = db.CashierShifts.AsNoTracking().FirstOrDefault(s => s.ShiftId == shiftId);
        if (shift == null) return null;

        var invoices = db.Invoices
            .AsNoTracking()
            .Where(i => i.ShiftId == shiftId && i.Status == InvoiceStatus.Completed)
            .ToList();

        var expenses = db.Expenses
            .AsNoTracking()
            .Where(e => e.ShiftId == shiftId)
            .ToList();

        shift.TotalInvoices = invoices.Count;
        shift.TotalSales = invoices.Sum(i => i.NetTotal);
        shift.CashSales = invoices.Where(i => i.PaymentMethod == PaymentMethods.Cash).Sum(i => i.NetTotal);
        shift.TransferSales = invoices.Where(i => i.PaymentMethod == PaymentMethods.Transfer).Sum(i => i.NetTotal);
        shift.BankSales = invoices.Where(i => i.PaymentMethod == PaymentMethods.Bank || i.PaymentMethod == PaymentMethods.Card).Sum(i => i.NetTotal);
        shift.TotalExpenses = expenses.Sum(e => e.Amount);
        shift.ExpectedBalance = shift.OpeningBalance + shift.CashSales - shift.TotalExpenses;
        return shift;
    }

    public (bool Success, string Message, CashierShift? ClosedShift) CloseShift(int shiftId, decimal actualBalance, string? notes = null)
    {
        using var db = new AppDbContext();
        var shift = db.CashierShifts.FirstOrDefault(s => s.ShiftId == shiftId && s.Status == ShiftStatus.Open);
        if (shift == null)
            return (false, "لا توجد وردية مفتوحة لإغلاقها.", null);

        var metrics = ComputeLiveShiftMetrics(shiftId);
        if (metrics != null)
        {
            shift.TotalInvoices = metrics.TotalInvoices;
            shift.TotalSales = metrics.TotalSales;
            shift.CashSales = metrics.CashSales;
            shift.TransferSales = metrics.TransferSales;
            shift.BankSales = metrics.BankSales;
            shift.TotalExpenses = metrics.TotalExpenses;
            shift.ExpectedBalance = metrics.ExpectedBalance;
        }

        shift.ActualBalance = actualBalance;
        shift.Difference = actualBalance - shift.ExpectedBalance;
        shift.ClosedAt = DateTime.Now;
        shift.Status = ShiftStatus.Closed;
        if (!string.IsNullOrWhiteSpace(notes))
            shift.Notes = notes;

        db.SaveChanges();
        if (AppSession.ActiveShift?.ShiftId == shift.ShiftId)
        {
            AppSession.ActiveShift = null;
            AppSession.NotifyShiftChanged();
        }

        var closedTimeStr = AppSession.FormatArabicDateTime12H(shift.ClosedAt.Value);
        AuditService.Log("إغلاق وردية", "CashierShift", shift.ShiftId,
            $"إغلاق وردية {shift.CashierName} بتاريخ {closedTimeStr}: المتوقع {shift.ExpectedBalance:N2} | الفعلي {shift.ActualBalance:N2} | الفرق {shift.Difference:N2}");
        return (true, $"تم إغلاق وردية «{shift.CashierName}» ({closedTimeStr}) بنجاح.", shift);
    }

    public List<CashierShift> GetShifts(int? userId = null)
    {
        using var db = new AppDbContext();
        var q = db.CashierShifts.AsNoTracking().AsQueryable();
        if (userId.HasValue)
            q = q.Where(s => s.UserId == userId.Value);

        var list = q.OrderByDescending(s => s.OpenedAt).Take(100).ToList();
        foreach (var s in list.Where(x => x.Status == ShiftStatus.Open))
        {
            var live = ComputeLiveShiftMetrics(s.ShiftId);
            if (live != null)
            {
                s.TotalInvoices = live.TotalInvoices;
                s.TotalSales = live.TotalSales;
                s.CashSales = live.CashSales;
                s.TransferSales = live.TransferSales;
                s.BankSales = live.BankSales;
                s.TotalExpenses = live.TotalExpenses;
                s.ExpectedBalance = live.ExpectedBalance;
            }
        }
        return list;
    }
}
