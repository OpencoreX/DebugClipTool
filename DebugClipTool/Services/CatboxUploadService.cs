using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;

namespace DebugClipTool.Services;

internal sealed class CatboxUploadService : IImageUploadService
{
    private readonly string _endpoint;
    private readonly string? _litterboxTime;
    private readonly string _label;

    public CatboxUploadService(string endpoint, string label, string? litterboxTime = null)
    {
        _endpoint = endpoint;
        _label = label;
        _litterboxTime = litterboxTime;
    }

    public string ProviderName => _label;

    public async Task<string> UploadImageAsync(byte[] imageBytes, CancellationToken cancellationToken = default)
    {
        Exception? lastError = null;

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                return await UploadOnceAsync(imageBytes, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (attempt < 2 && IsTransient(ex))
            {
                lastError = ex;
                await Task.Delay(TimeSpan.FromMilliseconds(400 * attempt), cancellationToken).ConfigureAwait(false);
            }
        }

        throw lastError ?? new InvalidOperationException("Upload failed.");
    }

    private async Task<string> UploadOnceAsync(byte[] imageBytes, CancellationToken cancellationToken)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("fileupload"), "reqtype");

        if (!string.IsNullOrWhiteSpace(_litterboxTime))
        {
            content.Add(new StringContent(_litterboxTime), "time");
        }

        var fileContent = new ByteArrayContent(imageBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(fileContent, "fileToUpload", "clipboard.jpg");

        using var response = await UploadHttp.PostMultipartAsync(_endpoint, content, cancellationToken).ConfigureAwait(false);
        var body = (await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)).Trim();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{_label} HTTP {(int)response.StatusCode}: {body}");
        }

        if (!Uri.TryCreate(body, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException($"{_label} unexpected response: {body}");
        }

        return body;
    }

    private static bool IsTransient(Exception ex)
    {
        return ex is HttpRequestException or TaskCanceledException or IOException;
    }
}
