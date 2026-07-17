namespace DebugClipTool.Services;

internal sealed class FallbackUploadService : IImageUploadService
{
    private readonly IReadOnlyList<IImageUploadService> _providers;

    public FallbackUploadService(IEnumerable<IImageUploadService> providers)
    {
        _providers = providers.ToList();
        if (_providers.Count == 0)
        {
            throw new InvalidOperationException("No upload providers configured.");
        }
    }

    public string ProviderName => string.Join(" / ", _providers.Select(p => p.ProviderName));

    public async Task<string> UploadImageAsync(byte[] imageBytes, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();

        foreach (var provider in _providers)
        {
            try
            {
                return await provider.UploadImageAsync(imageBytes, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                errors.Add($"{provider.ProviderName}: {UploadHttp.FormatException(ex)}");
            }
        }

        throw new InvalidOperationException(string.Join(" | ", errors));
    }
}
