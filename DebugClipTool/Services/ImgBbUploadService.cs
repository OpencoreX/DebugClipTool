using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DebugClipTool.Services;

internal sealed class ImgBbUploadService : IImageUploadService
{
    private readonly string _apiKey;

    public ImgBbUploadService(string apiKey)
    {
        _apiKey = apiKey;
    }

    public string ProviderName => "ImgBB";

    public async Task<string> UploadImageAsync(byte[] imageBytes, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new InvalidOperationException("ImgBB API key is empty.");
        }

        Exception? lastError = null;

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                return await UploadOnceAsync(imageBytes, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (attempt < 2 && ex is HttpRequestException or TaskCanceledException or IOException)
            {
                lastError = ex;
                await Task.Delay(TimeSpan.FromMilliseconds(400 * attempt), cancellationToken).ConfigureAwait(false);
            }
        }

        throw lastError ?? new InvalidOperationException("ImgBB upload failed.");
    }

    private async Task<string> UploadOnceAsync(byte[] imageBytes, CancellationToken cancellationToken)
    {
        var base64 = Convert.ToBase64String(imageBytes);

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["key"] = _apiKey,
            ["image"] = base64
        });

        using var response = await UploadHttp.PostMultipartAsync("https://api.imgbb.com/1/upload", content, cancellationToken)
            .ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        var parsed = JsonSerializer.Deserialize<ImgBbResponse>(body, JsonOptions);
        if (parsed?.Success == false || parsed?.StatusCode is not null and not 200)
        {
            var message = parsed?.Error?.Message ?? body;
            throw new InvalidOperationException($"ImgBB: {message}");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"ImgBB HTTP {(int)response.StatusCode}: {body}");
        }

        var directUrl = parsed?.Data?.Image?.Url
                        ?? parsed?.Data?.DisplayUrl
                        ?? parsed?.Data?.Url;

        if (string.IsNullOrWhiteSpace(directUrl))
        {
            throw new InvalidOperationException("ImgBB response did not contain an image URL.");
        }

        return directUrl;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class ImgBbResponse
    {
        [JsonPropertyName("success")]
        public bool? Success { get; set; }

        [JsonPropertyName("status_code")]
        public int? StatusCode { get; set; }

        [JsonPropertyName("error")]
        public ImgBbError? Error { get; set; }

        [JsonPropertyName("data")]
        public ImgBbData? Data { get; set; }
    }

    private sealed class ImgBbError
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }

    private sealed class ImgBbData
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }

        [JsonPropertyName("display_url")]
        public string? DisplayUrl { get; set; }

        [JsonPropertyName("image")]
        public ImgBbImage? Image { get; set; }
    }

    private sealed class ImgBbImage
    {
        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }
}
