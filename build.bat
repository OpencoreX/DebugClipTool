@echo off
setlocal EnableExtensions
cd /d "%~dp0"
dotnet build "%~dp0DebugClipTool\DebugClipTool.csproj" -c Release
exit /b %ERRORLEVEL%
