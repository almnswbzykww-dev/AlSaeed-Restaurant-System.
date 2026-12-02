@echo off
setlocal
call "%~dp0BuildAndRun.bat"
set "EXIT_CODE=%ERRORLEVEL%"
endlocal & exit /b %EXIT_CODE%
