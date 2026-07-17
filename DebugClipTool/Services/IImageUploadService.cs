namespace DebugClipTool.Services;

internal interface IImageUploadService
{
    string ProviderName { get; }

    Task<string> UploadImageAsync(byte[] pngBytes, CancellationToken cancellationToken = default);
}
