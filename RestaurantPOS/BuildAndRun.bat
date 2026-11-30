@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo ========================================================
echo   مطعم السعيد - تنظيف وبناء وتشغيل النظام النهائي
echo ========================================================

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [خطأ] لم يتم العثور على حزمة .NET 10 SDK على هذا الجهاز.
    echo يرجى تثبيت .NET 10.0 SDK من موقع Microsoft ثم إعادة التشغيل.
    pause
    exit /b 1
)

echo [1/4] جاري تنظيف ملفات البناء السابقة (Clean)...
dotnet clean RestaurantPOS.sln -c Release >nul 2>nul

echo [2/4] جاري استعادة جميع المكتبات المطلوبة (NuGet Restore)...
dotnet restore RestaurantPOS.sln
if errorlevel 1 (
    echo [خطأ] فشل تحميل المكتبات المطلوبة.
    pause
    exit /b 1
)

echo [3/4] جاري بناء النظام (Release Build)...
dotnet build RestaurantPOS.sln -c Release --no-restore
if errorlevel 1 (
    echo [خطأ] فشل بناء المشروع.
    pause
    exit /b 1
)

set "EXE_PATH=%~dp0RestaurantPOS\bin\Release\net10.0-windows\AlSaeedRestaurantPOS.exe"
set "ICON_PATH=%~dp0RestaurantPOS\Assets\app_icon.ico"
if exist "%EXE_PATH%" (
    powershell -NoProfile -Command "try { $ws = New-Object -ComObject WScript.Shell; $desk = [Environment]::GetFolderPath('Desktop'); $lnk = $ws.CreateShortcut((Join-Path $desk 'مطعم السعيد - الكاشير.lnk')); $lnk.TargetPath = '%EXE_PATH%'; $lnk.WorkingDirectory = (Split-Path '%EXE_PATH%'); if (Test-Path '%ICON_PATH%') { $lnk.IconLocation = '%ICON_PATH%,0' }; $lnk.Save() } catch {}" >nul 2>nul
)

echo [4/4] جاري تشغيل نظام مطعم السعيد...
dotnet run --project RestaurantPOS\RestaurantPOS.csproj -c Release --no-build
if errorlevel 1 (
    echo [خطأ] توقف التشغيل بسبب خطأ غير متوقع.
    pause
    exit /b 1
)
