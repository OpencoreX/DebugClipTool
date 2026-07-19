# DebugClipTool

Compact WPF utility for debug workflows: OCR error text from clipboard screenshots and upload clipboard images to ImgBB.

## NuGet Packages

| Package | Purpose |
|---------|---------|
| `WPF-UI` | Fluent / Windows 11 style UI (`FluentWindow`, themed controls) |
| `Tesseract` | OCR engine wrapper |
| `System.Drawing.Common` | Convert WPF `BitmapSource` to `Bitmap` for Tesseract |

Install (already in `.csproj`):

```powershell
dotnet add package WPF-UI
dotnet add package Tesseract
dotnet add package System.Drawing.Common
```

## tessdata setup

Tesseract needs `eng.traineddata` in a `tessdata` folder next to the executable.

**First run:** the app downloads `eng.traineddata` automatically if it is missing (no `setup-tessdata.bat` required).

Manual fallback: run `scripts\setup-tessdata.bat` or copy [eng.traineddata](https://github.com/tesseract-ocr/tessdata/raw/main/eng.traineddata) into `DebugClipTool\tessdata\`.

For Thai + English OCR, also add `tha.traineddata` and change language in `OcrService.cs` to `"eng+tha"`.

## ImgBB API key (optional)

**Default:** `UploadProvider: Auto` uses **Catbox** (free, no key) when ImgBB key is empty.

To use ImgBB instead:

1. Get a free API key at https://api.imgbb.com/
2. Edit `DebugClipTool\appsettings.json`:

```json
{
  "ImgBbApiKey": "your_key_here",
  "UploadProvider": "Auto"
}
```

Or set env var `IMGBB_API_KEY`.

`UploadProvider` values: `Auto` | `Catbox` | `ImgBb`

## Build & run

```bat
build.bat
DebugClipTool\bin\Release\net8.0-windows\DebugClipTool.exe
```

Publish portable folder:

```bat
publish-public.bat
```

Output: `publish\public\`

## Usage

1. **Capture Region** (or **Ctrl+Shift+D**) — tool hides, drag a box, upload from memory, direct URL goes to clipboard.
2. **Grab Error Text** — OCR clipboard image → copy text to clipboard → `Ctrl+V` in chat.
3. **Get Image Link** — upload image already on clipboard → copy direct URL to clipboard.

Win+Shift+S still works; the tool window is excluded from system captures.

Window is always on top, docked bottom-right of the work area.
