using System.IO;
using System.Text.Json;

namespace DebugClipTool.Services;

internal sealed class AppSettings
{
    public string ImgBbApiKey { get; set; } = string.Empty;

    /// <summary>Auto | Catbox | ImgBb</summary>
    public string UploadProvider { get; set; } = "Auto";
}

internal static class AppSettingsLoader
{
    public static AppSettings Load()
    {
        var settings = new AppSettings();

        var envKey = Environment.GetEnvironmentVariable("IMGBB_API_KEY");
        if (!string.IsNullOrWhiteSpace(envKey))
        {
            settings.ImgBbApiKey = envKey.Trim();
        }

        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            return settings;
        }

        var json = File.ReadAllText(path);
        var fromFile = JsonSerializer.Deserialize<AppSettings>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (fromFile is null)
        {
            return settings;
        }

        if (string.IsNullOrWhiteSpace(settings.ImgBbApiKey))
        {
            settings.ImgBbApiKey = fromFile.ImgBbApiKey;
        }

        settings.UploadProvider = fromFile.UploadProvider;
        return settings;
    }

    public static string TessDataDirectory => Path.Combine(AppContext.BaseDirectory, "tessdata");

    public static string EnglishTrainedDataPath => Path.Combine(TessDataDirectory, "eng.traineddata");

    public static bool HasValidImgBbKey(AppSettings settings)
    {
        return !string.IsNullOrWhiteSpace(settings.ImgBbApiKey)
               && !settings.ImgBbApiKey.Contains("YOUR_IMGBB", StringComparison.OrdinalIgnoreCase);
    }
}
