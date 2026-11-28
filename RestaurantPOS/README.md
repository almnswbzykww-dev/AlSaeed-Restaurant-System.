# نظام كاشير مطعم السعيد (RestaurantPOS)

برنامج سطح مكتب احترافي لنظام Windows يعمل بدون إنترنت 100% باستخدام **C# / WPF / .NET / SQLite / Entity Framework Core**.

## المتطلبات للتشغيل على Windows
1. نظام التشغيل: Windows 10 أو Windows 11.
2. Visual Studio 2022 (الإصدار 17.8 فأحدث) مع حزمة **.NET Desktop Development** (أو Visual Studio 2026 مع .NET 10 SDK).
3. .NET 8.0 SDK (LTS) — أو يمكن تعديل `<TargetFramework>net8.0-windows</TargetFramework>` في ملف `RestaurantPOS.csproj` إلى `net10.0-windows` عند استخدام .NET 10.

## خطوات التشغيل
1. افتح ملف الحل `RestaurantPOS.sln` باستخدام **Visual Studio**.
2. تأكد من استعادة حزم NuGet تلقائيًا (أو عبر الأمر: `dotnet restore`).
3. اضغط **F5** للتشغيل.
4. عند التشغيل الأول:
   - يتم إنشاء قاعدة البيانات المحلية SQLite (`Database/alsaeed_pos.db`) تلقائيًا وتهيئة الجداول الـ 16 (`Users`, `Categories`, `Products`, `Customers`, `Invoices`, `InvoiceItems`, `Payments`, `Expenses`, `Suppliers`, `Purchases`, `PurchaseItems`, `Inventory`, `InventoryTransactions`, `CashierShifts`, `Settings`, `AuditLogs`).
   - يتم إنشاء المستخدم الافتراضي:
     - اسم المستخدم: `admin`
     - كلمة المرور: `1234`
     - الصلاحية: `Admin`
   - تفتح شاشة تسجيل الدخول ذات الإطار البنفسجي المتدرج، وبعد الدخول تفتح الشاشة الرئيسية للوصول إلى جميع الشاشات الـ 15 (الرئيسية، شاشة الكاشير، الأصناف، التصنيفات، الفواتير، المبيعات، العملاء، المخزون، المشتريات، الموردون، المصروفات، التقارير، الورديات، المستخدمون، الإعدادات).

## بناء نسخة قابلة للتثبيت / ملف تشغيل مستقل (Offline EXE)
لتوليد نسخة تعمل على أي جهاز Windows بدون الحاجة لتثبيت Visual Studio:
```powershell
dotnet publish RestaurantPOS\RestaurantPOS.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
سيتم إنتاج ملف التشغيل داخل:
`RestaurantPOS\bin\Release\net8.0-windows\win-x64\publish\`
