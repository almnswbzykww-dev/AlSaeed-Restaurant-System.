using Microsoft.EntityFrameworkCore;
using RestaurantPOS.Data;
using RestaurantPOS.Models;

namespace RestaurantPOS.Services;

public class AuthService
{
    private static string NormalizeLoginKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return value.Trim()
            .Replace("\u0640", string.Empty)
            .Replace('أ', 'ا')
            .Replace('إ', 'ا')
            .Replace('آ', 'ا')
            .Replace('ى', 'ي')
            .Replace('ة', 'ه')
            .ToLowerInvariant();
    }

    public User? Authenticate(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return null;

        using var db = new AppDbContext();
        var rawClean = username.Trim();
        var normInput = NormalizeLoginKey(rawClean);
        var trimmedPass = password.Trim();

        var activeUsers = db.Users
            .AsNoTracking()
            .Where(u => u.IsActive)
            .ToList();

        var user = activeUsers.FirstOrDefault(u =>
            (NormalizeLoginKey(u.Username) == normInput
             || NormalizeLoginKey(u.DisplayName) == normInput
             || u.UserId.ToString() == rawClean)
            && (PasswordHasher.Verify(password, u.PasswordHash)
                || (!string.IsNullOrEmpty(trimmedPass) && PasswordHasher.Verify(trimmedPass, u.PasswordHash))));

        if (user == null)
            return null;

        AppSession.CurrentUser = user;
        AppSession.CurrentSettings = db.Settings.AsNoTracking().FirstOrDefault() ?? new Setting();
        AppSession.ActiveShift = db.CashierShifts
            .AsNoTracking()
            .OrderByDescending(s => s.OpenedAt)
            .FirstOrDefault(s => s.UserId == user.UserId && s.Status == ShiftStatus.Open);

        AuditService.Log("تسجيل دخول", "User", user.UserId, $"تسجيل دخول المستخدم {user.DisplayName} ({user.RoleArabic})");
        return user;
    }

    public List<User> GetAllUsers()
    {
        using var db = new AppDbContext();
        return db.Users.AsNoTracking().OrderBy(u => u.UserId).ToList();
    }

    public (bool Success, string Message) CreateUser(string username, string password, string displayName, UserRole role)
    {
        if (!AppSession.IsAdmin)
            return (false, "هذه العملية متاحة للمدير فقط.");

        var cleanUser = username.Trim();
        var cleanDisplay = displayName.Trim();
        if (string.IsNullOrWhiteSpace(cleanUser) && !string.IsNullOrWhiteSpace(cleanDisplay))
            cleanUser = cleanDisplay;
        if (string.IsNullOrWhiteSpace(cleanDisplay) && !string.IsNullOrWhiteSpace(cleanUser))
            cleanDisplay = cleanUser;

        if (string.IsNullOrWhiteSpace(cleanUser) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(cleanDisplay))
            return (false, "يرجى إدخال اسم المستخدم وكلمة المرور والاسم الكامل.");

        using var db = new AppDbContext();
        var normalized = NormalizeLoginKey(cleanUser);
        var allUsers = db.Users.AsNoTracking().ToList();
        if (allUsers.Any(u => NormalizeLoginKey(u.Username) == normalized))
            return (false, "اسم المستخدم مسجل مسبقًا.");

        var cleanPassword = password.Trim();
        var user = new User
        {
            Username = cleanUser,
            PasswordHash = PasswordHasher.Hash(cleanPassword),
            DisplayName = cleanDisplay,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        db.Users.Add(user);
        db.SaveChanges();

        AuditService.Log("إضافة مستخدم", "User", user.UserId, $"تم إنشاء المستخدم {user.Username} ({user.DisplayName}) بصلاحية {user.RoleArabic}");
        return (true, $"تم إضافة {user.RoleArabic} «{user.DisplayName}» بنجاح — يمكنك الدخول باسم ({user.Username}) أو ({user.DisplayName}).");
    }

    public (bool Success, string Message) UpdateUser(int userId, string displayName, UserRole role, bool isActive, string? newPassword = null)
    {
        if (!AppSession.IsAdmin)
            return (false, "هذه العملية متاحة للمدير فقط.");

        using var db = new AppDbContext();
        var user = db.Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null)
            return (false, "المستخدم غير موجود.");

        if ((user.UserId == 1 || user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase)) && (!isActive || role != UserRole.Admin))
            return (false, "لا يمكن تعطيل حساب المدير الرئيسي أو تغيير صلاحيته.");

        user.DisplayName = displayName.Trim();
        user.Role = role;
        user.IsActive = isActive;
        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            user.PasswordHash = PasswordHasher.Hash(newPassword);
        }

        db.SaveChanges();
        AuditService.Log("تعديل مستخدم", "User", user.UserId, $"تعديل بيانات المستخدم {user.Username}");
        return (true, "تم تحديث بيانات المستخدم بنجاح.");
    }

    public (bool Success, string Message) ResetUserPassword(int userId, string newPassword)
    {
        if (!AppSession.IsAdmin)
            return (false, "هذه العملية متاحة للمدير فقط.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            return (false, "كلمة المرور الجديدة يجب أن تكون 4 أحرف على الأقل.");

        using var db = new AppDbContext();
        var user = db.Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null)
            return (false, "المستخدم غير موجود.");

        user.PasswordHash = PasswordHasher.Hash(newPassword);
        db.SaveChanges();
        AuditService.Log("تغيير كلمة مرور مستخدم", "User", user.UserId, $"تغيير كلمة مرور المستخدم {user.Username}");
        return (true, $"تم تغيير كلمة مرور «{user.DisplayName}» بنجاح.");
    }

    public (bool Success, string Message) ToggleUserActive(int userId)
    {
        if (!AppSession.IsAdmin)
            return (false, "هذه العملية متاحة للمدير فقط.");

        using var db = new AppDbContext();
        var user = db.Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null)
            return (false, "المستخدم غير موجود.");

        if (user.UserId == 1 || user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase))
            return (false, "لا يمكن تعطيل حساب المدير الرئيسي.");

        user.IsActive = !user.IsActive;
        db.SaveChanges();
        var stateText = user.IsActive ? "تفعيل" : "تعطيل";
        AuditService.Log($"{stateText} مستخدم", "User", user.UserId, $"{stateText} حساب {user.Username}");
        return (true, $"تم {stateText} حساب «{user.DisplayName}» بنجاح.");
    }

    public (bool Success, string Message) ChangeOwnPassword(string currentPassword, string newPassword)
    {
        if (AppSession.CurrentUser == null)
            return (false, "لا يوجد مستخدم مسجل.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            return (false, "كلمة المرور الجديدة يجب أن تكون 4 أحرف على الأقل.");

        using var db = new AppDbContext();
        var user = db.Users.FirstOrDefault(u => u.UserId == AppSession.CurrentUser.UserId);
        if (user == null)
            return (false, "المستخدم غير موجود.");

        if (!PasswordHasher.Verify(currentPassword, user.PasswordHash))
            return (false, "كلمة المرور الحالية غير صحيحة.");

        user.PasswordHash = PasswordHasher.Hash(newPassword);
        db.SaveChanges();
        AppSession.CurrentUser = user;
        AuditService.Log("تغيير كلمة المرور", "User", user.UserId, "تم تغيير كلمة المرور بنجاح");
        return (true, "تم تغيير كلمة المرور بنجاح.");
    }

    public User? GetPrimaryAdmin()
    {
        using var db = new AppDbContext();
        return db.Users.AsNoTracking().FirstOrDefault(u => u.UserId == 1 && u.Role == UserRole.Admin)
            ?? db.Users.AsNoTracking().FirstOrDefault(u => u.Username.ToLower() == "admin")
            ?? db.Users.AsNoTracking().OrderBy(u => u.UserId).FirstOrDefault(u => u.Role == UserRole.Admin && u.IsActive);
    }

    public (bool Success, string Message) ChangeAdminPassword(string currentPassword, string newPassword)
    {
        if (!AppSession.IsAdmin)
            return (false, "تعديل كلمة مرور مدير النظام متاح للمدير فقط.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            return (false, "كلمة المرور الجديدة يجب أن تكون 4 أحرف على الأقل.");

        using var db = new AppDbContext();
        var adminUser = db.Users.FirstOrDefault(u => u.UserId == 1 && u.Role == UserRole.Admin)
            ?? db.Users.FirstOrDefault(u => u.Username.ToLower() == "admin")
            ?? db.Users.OrderBy(u => u.UserId).FirstOrDefault(u => u.Role == UserRole.Admin && u.IsActive);

        if (adminUser == null)
            return (false, "حساب مدير النظام غير موجود.");

        if (!PasswordHasher.Verify(currentPassword, adminUser.PasswordHash))
            return (false, "كلمة المرور الحالية لمدير النظام غير صحيحة.");

        adminUser.PasswordHash = PasswordHasher.Hash(newPassword);
        db.SaveChanges();

        if (AppSession.CurrentUser?.UserId == adminUser.UserId)
            AppSession.CurrentUser = adminUser;

        AuditService.Log("تغيير كلمة مرور مدير النظام", "User", adminUser.UserId, $"تم تحديث كلمة مرور مدير النظام ({adminUser.Username})");
        return (true, "تم تعديل كلمة مرور مدير النظام بنجاح.");
    }

    public (bool Success, string Message) UpdateAdminAccount(string username, string displayName, string? currentPassword = null, string? newPassword = null)
    {
        if (!AppSession.IsAdmin)
            return (false, "تعديل بيانات مدير النظام متاح للمدير فقط.");

        var cleanUser = (username ?? string.Empty).Trim();
        var cleanDisplay = (displayName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleanUser) || string.IsNullOrWhiteSpace(cleanDisplay))
            return (false, "يرجى إدخال اسم الدخول والاسم الكامل لمدير النظام.");

        using var db = new AppDbContext();
        var adminUser = db.Users.FirstOrDefault(u => u.UserId == 1 && u.Role == UserRole.Admin)
            ?? db.Users.FirstOrDefault(u => u.Username.ToLower() == "admin")
            ?? db.Users.OrderBy(u => u.UserId).FirstOrDefault(u => u.Role == UserRole.Admin && u.IsActive);

        if (adminUser == null)
            return (false, "حساب مدير النظام غير موجود.");

        var normalized = NormalizeLoginKey(cleanUser);
        var otherUsers = db.Users.AsNoTracking().Where(u => u.UserId != adminUser.UserId).ToList();
        if (otherUsers.Any(u => NormalizeLoginKey(u.Username) == normalized))
            return (false, "اسم الدخول مستخدم لحساب آخر بالفعل.");

        bool wantsPasswordChange = !string.IsNullOrEmpty(newPassword) || !string.IsNullOrEmpty(currentPassword);
        if (wantsPasswordChange)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
                return (false, "كلمة المرور الجديدة يجب أن تكون 4 أحرف على الأقل.");

            var trimmedCurrent = (currentPassword ?? string.Empty).Trim();
            if (!PasswordHasher.Verify(currentPassword ?? string.Empty, adminUser.PasswordHash)
                && (string.IsNullOrEmpty(trimmedCurrent) || !PasswordHasher.Verify(trimmedCurrent, adminUser.PasswordHash)))
            {
                return (false, "كلمة المرور الحالية لمدير النظام غير صحيحة.");
            }

            adminUser.PasswordHash = PasswordHasher.Hash(newPassword.Trim());
        }

        adminUser.Username = cleanUser;
        adminUser.DisplayName = cleanDisplay;
        db.SaveChanges();

        if (AppSession.CurrentUser?.UserId == adminUser.UserId)
        {
            AppSession.CurrentUser = adminUser;
            AppSession.NotifySettingsChanged();
        }

        AuditService.Log(
            "تحديث بيانات مدير النظام",
            "User",
            adminUser.UserId,
            wantsPasswordChange
                ? $"تم تحديث اسم وكلمة مرور مدير النظام ({adminUser.Username} - {adminUser.DisplayName})"
                : $"تم تحديث اسم مدير النظام ({adminUser.Username} - {adminUser.DisplayName})");

        return (true, wantsPasswordChange
            ? "تم حفظ بيانات وكلمة مرور مدير النظام بنجاح."
            : "تم حفظ اسم مدير النظام بنجاح.");
    }
}
