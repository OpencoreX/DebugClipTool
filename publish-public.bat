@echo off
setlocal EnableExtensions
cd /d "%~dp0"
set "PUBLISH=%~dp0publish\public"
set "OUT=%~dp0DebugClipTool\bin\Release\net8.0-windows"

call "%~dp0build.bat" || exit /b 1

if exist "%PUBLISH%" rmdir /s /q "%PUBLISH%"
mkdir "%PUBLISH%"

xcopy /E /I /Y "%OUT%\*" "%PUBLISH%\" >nul

echo Published: %PUBLISH%
exit /b 0
