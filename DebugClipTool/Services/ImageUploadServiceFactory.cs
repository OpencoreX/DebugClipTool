namespace DebugClipTool.Services;

internal static class ImageUploadServiceFactory
{
    public static IImageUploadService Create(AppSettings settings)
    {
        var provider = settings.UploadProvider.Trim();

        if (provider.Equals("ImgBb", StringComparison.OrdinalIgnoreCase))
        {
            if (!AppSettingsLoader.HasValidImgBbKey(settings))
            {
                throw new InvalidOperationException(
                    "UploadProvider is ImgBb but ImgBbApiKey is missing. Set appsettings.json or IMGBB_API_KEY.");
            }

            return new ImgBbUploadService(settings.ImgBbApiKey.Trim());
        }

        if (provider.Equals("Catbox", StringComparison.OrdinalIgnoreCase))
        {
            return new CatboxUploadService("https://catbox.moe/user/api.php", "Catbox");
        }

        if (provider.Equals("Litterbox", StringComparison.OrdinalIgnoreCase))
        {
            return new CatboxUploadService(
                "https://litterbox.catbox.moe/resources/internals/api.php",
                "Litterbox",
                litterboxTime: "72h");
        }

        var chain = new List<IImageUploadService>
        {
            new CatboxUploadService("https://catbox.moe/user/api.php", "Catbox"),
            new CatboxUploadService(
                "https://litterbox.catbox.moe/resources/internals/api.php",
                "Litterbox",
                litterboxTime: "72h")
        };

        if (AppSettingsLoader.HasValidImgBbKey(settings))
        {
            chain.Add(new ImgBbUploadService(settings.ImgBbApiKey.Trim()));
        }

        return new FallbackUploadService(chain);
    }
}
