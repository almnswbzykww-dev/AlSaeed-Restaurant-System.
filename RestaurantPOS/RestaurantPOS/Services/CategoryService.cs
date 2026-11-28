using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class CategoryService
{
    public List<Category> GetCategories(bool includeInactive = true, string search = "")
    {
        using var db = new AppDbContext();
        var q = db.Categories.AsNoTracking().AsQueryable();
        if (!includeInactive) q = q.Where(c => c.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var t = search.Trim();
            q = q.Where(c => c.Name.Contains(t));
        }
        return q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToList();
    }

    public (bool Success, string Message) SaveCategory(Category model)
    {
        if (!AppSession.IsAdmin) return (false, "إدارة التصنيفات متاحة للمدير فقط.");
        if (string.IsNullOrWhiteSpace(model.Name)) return (false, "يرجى إدخال اسم التصنيف.");

        using var db = new AppDbContext();
        var clean = model.Name.Trim();

        if (model.CategoryId == 0)
        {
            if (db.Categories.Any(c => c.Name == clean))
                return (false, "اسم التصنيف موجود مسبقًا.");

            var nextOrder = model.DisplayOrder > 0
                ? model.DisplayOrder
                : ((db.Categories.Max(c => (int?)c.DisplayOrder) ?? 0) + 1);

            var entity = new Category
            {
                Name = clean,
                DisplayOrder = nextOrder,
                IsActive = model.IsActive,
                CreatedAt = DateTime.Now
            };
            db.Categories.Add(entity);
            db.SaveChanges();
            AuditService.Log("إضافة تصنيف", "Category", entity.CategoryId, $"إضافة التصنيف: {clean}");
            return (true, "تم إضافة التصنيف بنجاح.");
        }
        else
        {
            var existing = db.Categories.FirstOrDefault(c => c.CategoryId == model.CategoryId);
            if (existing == null) return (false, "التصنيف غير موجود.");
            if (db.Categories.Any(c => c.Name == clean && c.CategoryId != model.CategoryId))
                return (false, "اسم التصنيف مستخدم مسبقًا.");

            existing.Name = clean;
            existing.DisplayOrder = model.DisplayOrder;
            existing.IsActive = model.IsActive;
            db.SaveChanges();
            AuditService.Log("تعديل تصنيف", "Category", existing.CategoryId, $"تعديل التصنيف: {clean}");
            return (true, "تم تحديث التصنيف بنجاح.");
        }
    }

    public (bool Success, string Message) ToggleCategoryActive(int categoryId)
    {
        if (!AppSession.IsAdmin) return (false, "هذه الصلاحية للمدير فقط.");
        using var db = new AppDbContext();
        var cat = db.Categories.FirstOrDefault(c => c.CategoryId == categoryId);
        if (cat == null) return (false, "التصنيف غير موجود.");

        cat.IsActive = !cat.IsActive;
        db.SaveChanges();
        var action = cat.IsActive ? "تفعيل" : "حذف منطقي";
        AuditService.Log($"{action} تصنيف", "Category", cat.CategoryId, $"{action} التصنيف {cat.Name}");
        return (true, cat.IsActive ? "تم تفعيل التصنيف بنجاح." : "تم إيقاف التصنيف (حذف منطقي) بنجاح.");
    }
}
