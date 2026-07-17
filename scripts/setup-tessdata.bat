@echo off
setlocal EnableExtensions
cd /d "%~dp0"
set "ROOT=%~dp0DebugClipTool"
set "TESS=%ROOT%\tessdata"

if not exist "%TESS%" mkdir "%TESS%"

if exist "%TESS%\eng.traineddata" (
    echo tessdata already present.
    exit /b 0
)

echo Downloading eng.traineddata...
powershell -NoProfile -Command "Invoke-WebRequest -Uri 'https://github.com/tesseract-ocr/tessdata/raw/main/eng.traineddata' -OutFile '%TESS%\eng.traineddata'"
if errorlevel 1 exit /b 1

echo Done: %TESS%\eng.traineddata
exit /b 0
