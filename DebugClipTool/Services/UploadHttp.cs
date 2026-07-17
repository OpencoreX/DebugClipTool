using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace DebugClipTool.Services;

internal static class UploadHttp
{
    private static readonly SocketsHttpHandler Handler = new()
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        ConnectTimeout = TimeSpan.FromSeconds(30),
        AutomaticDecompression = DecompressionMethods.All
    };

    private static readonly HttpClient Client = new(Handler)
    {
        Timeout = TimeSpan.FromSeconds(120)
    };

    static UploadHttp()
    {
        Client.DefaultRequestHeaders.UserAgent.ParseAdd("DebugClipTool/1.0");
    }

    public static async Task<HttpResponseMessage> PostMultipartAsync(
        string url,
        HttpContent content,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = content,
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact
        };

        return await Client.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    public static string FormatException(Exception ex)
    {
        var parts = new List<string>();
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (!string.IsNullOrWhiteSpace(current.Message))
            {
                parts.Add(current.Message);
            }
        }

        return string.Join(" -> ", parts.Distinct());
    }
}
