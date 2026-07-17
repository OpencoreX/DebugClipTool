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

Tesseract needs trained language data in a `tessdata` folder next to the executable.

1. Run `scripts\setup-tessdata.bat` once (downloads `eng.traineddata` from GitHub).
2. Or manually download [eng.traineddata](https://github.com/tesseract-ocr/tessdata/raw/main/eng.traineddata) into `DebugClipTool\tessdata\`.
3. Build copies `tessdata\**` to output via `.csproj` `CopyToOutputDirectory`.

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

1. `Win+Shift+S` — capture error screenshot to clipboard.
2. **Grab Error Text** — OCR → copy text to clipboard → `Ctrl+V` in chat.
3. **Get Image Link** — upload PNG → copy direct URL to clipboard.

Window is 350×200, always on top, docked bottom-right of work area.
