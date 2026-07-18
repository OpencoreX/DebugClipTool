using System.IO;
using System.Net.Http;

namespace DebugClipTool.Services;

internal static class TessDataEnsurer
{
    private const string DownloadUrl = "https://github.com/tesseract-ocr/tessdata/raw/main/eng.traineddata";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    public static async Task EnsureEnglishAsync(IProgress<string>? progress = null)
    {
        if (File.Exists(AppSettingsLoader.EnglishTrainedDataPath))
        {
            return;
        }

        progress?.Report("Downloading OCR data...");
        Directory.CreateDirectory(AppSettingsLoader.TessDataDirectory);

        await using var stream = await Http.GetStreamAsync(DownloadUrl);
        await using var file = File.Create(AppSettingsLoader.EnglishTrainedDataPath);
        await stream.CopyToAsync(file);

        progress?.Report("OCR data ready.");
    }
}