using System.Drawing;
using System.IO;
using Tesseract;

namespace DebugClipTool.Services;

internal sealed class OcrService : IDisposable
{
    private readonly string _tessDataPath;
    private TesseractEngine? _engine;

    public OcrService()
    {
        _tessDataPath = Path.Combine(AppContext.BaseDirectory, "tessdata");
    }

    public string ExtractText(Bitmap bitmap)
    {
        EnsureEngine();

        using var stream = new MemoryStream();
        bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);

        using var pix = Pix.LoadFromMemory(stream.ToArray());
        using var page = _engine!.Process(pix);
        return page.GetText().Trim();
    }

    public bool IsTessDataAvailable()
    {
        var engFile = Path.Combine(_tessDataPath, "eng.traineddata");
        return File.Exists(engFile);
    }

    private void EnsureEngine()
    {
        if (_engine is not null)
        {
            return;
        }

        if (!IsTessDataAvailable())
        {
            throw new FileNotFoundException(
                "Missing tessdata/eng.traineddata. Copy tessdata folder next to the executable.",
                Path.Combine(_tessDataPath, "eng.traineddata"));
        }

        _engine = new TesseractEngine(_tessDataPath, "eng", EngineMode.Default);
    }

    public void Dispose()
    {
        _engine?.Dispose();
        _engine = null;
    }
}
