@echo off
setlocal
set "ROOT_DIR=%~dp0"
set "SLN_PATH=%ROOT_DIR%RestaurantPOS.sln"
set "PROJ_PATH=%ROOT_DIR%RestaurantPOS\RestaurantPOS.csproj"
set "EXE_PATH=%ROOT_DIR%RestaurantPOS\bin\Release\net10.0-windows\AlSaeedRestaurantPOS.exe"

cd /d "%ROOT_DIR%"
if errorlevel 1 goto :dir_error

echo ========================================================
echo   AlSaeed Restaurant POS - Build and Run
echo ========================================================

where dotnet >nul 2>nul
if errorlevel 1 goto :no_dotnet

if not exist "%SLN_PATH%" goto :missing_sln

echo [1/3] Restoring NuGet packages...
dotnet restore "%SLN_PATH%"
if errorlevel 1 goto :restore_error

echo [2/3] Building project (Release)...
dotnet build "%SLN_PATH%" -c Release --no-restore
if errorlevel 1 goto :build_error

echo [3/3] Starting AlSaeedRestaurantPOS...
if exist "%EXE_PATH%" goto :run_exe

dotnet run --project "%PROJ_PATH%" -c Release --no-build
if errorlevel 1 goto :run_error
goto :done

:run_exe
"%EXE_PATH%"
if errorlevel 1 goto :run_error

:done
endlocal
exit /b 0

:dir_error
echo [ERROR] Could not change to project directory: "%ROOT_DIR%"
pause
endlocal
exit /b 1

:no_dotnet
echo [ERROR] .NET SDK was not found on this machine.
echo Please install .NET 10.0 SDK from Microsoft and try again.
pause
endlocal
exit /b 1

:missing_sln
echo [ERROR] Solution file not found: "%SLN_PATH%"
pause
endlocal
exit /b 1

:restore_error
echo [ERROR] dotnet restore failed.
pause
endlocal
exit /b 1

:build_error
echo [ERROR] dotnet build failed.
pause
endlocal
exit /b 1

:run_error
echo [ERROR] Application exited with an error.
pause
endlocal
exit /b 1
