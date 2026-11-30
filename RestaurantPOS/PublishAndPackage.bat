@echo off
chcp 65001 >nul
cd /d "%~dp0RestaurantPOS"

echo ========================================================================
echo   مطعم السعيد - نشر ملف EXE واحد وإنشاء حزمة التثبيت (SaeedRestaurant_Setup)
echo ========================================================================

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [خطأ] لم يتم العثور على .NET 10 SDK على هذا الجهاز.
    echo يرجى تثبيت .NET 10.0 SDK من Microsoft ثم إعادة المحاولة.
    pause
    exit /b 1
)

echo [1/3] جاري تنظيف واستعادة المكتبات...
dotnet restore RestaurantPOS.csproj
if errorlevel 1 (
    echo [خطأ] فشل استعادة حزم NuGet.
    pause
    exit /b 1
)

echo [2/3] جاري إنشاء ملف EXE واحد مضغوط ومستقل (Self-Contained Win-x64)...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true
if errorlevel 1 (
    echo [خطأ] فشل عملية dotnet publish.
    pause
    exit /b 1
)

set "PUBLISHED_EXE=%~dp0RestaurantPOS\bin\Release\net10.0-windows\win-x64\publish\AlSaeedRestaurantPOS.exe"
if not exist "%PUBLISHED_EXE%" (
    echo [خطأ] لم يتم العثور على الملف التنفيذي الناتج: %PUBLISHED_EXE%
    pause
    exit /b 1
)
echo [تم] تم إنشاء ملف EXE واحد بنجاح: %PUBLISHED_EXE%

echo [3/3] البحث عن Inno Setup Compiler لإنشاء SaeedRestaurant_Setup.exe...
set "ISCC_EXE="
for %%P in (
    "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
    "%ProgramFiles%\Inno Setup 6\ISCC.exe"
    "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
) do (
    if exist "%%~P" set "ISCC_EXE=%%~P"
)

if "%ISCC_EXE%"=="" (
    where iscc >nul 2>nul
    if not errorlevel 1 set "ISCC_EXE=iscc"
)

if "%ISCC_EXE%"=="" (
    echo [تنبيه] لم يتم العثور على Inno Setup Compiler على هذا الجهاز.
    echo يمكنك فتح الملف التالي يدوياً في Inno Setup ثم الضغط على Ctrl+F9:
    echo   %~dp0RestaurantPOS\Setup.iss
    pause
    exit /b 0
)

"%ISCC_EXE%" "Setup.iss"
if errorlevel 1 (
    echo [خطأ] فشل تجميع ملف التثبيت Setup.iss.
    pause
    exit /b 1
)

echo ========================================================================
echo   تم النشر والتغليف بنجاح!
echo   - ملف EXE المستقل: %PUBLISHED_EXE%
echo   - ملف التثبيت:     %~dp0RestaurantPOS\installer_output\SaeedRestaurant_Setup.exe
echo ========================================================================
pause
