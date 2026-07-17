using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DebugClipTool.Services;

internal static class ClipboardImageHelper
{
    private const int MaxUploadDimension = 1920;
    private const int JpegQuality = 88;

    public static BitmapSource? TryGetImageFromClipboard()
    {
        if (!Clipboard.ContainsImage())
        {
            return null;
        }

        return Clipboard.GetImage();
    }

    public static byte[] ToUploadBytes(BitmapSource source)
    {
        var scaled = ScaleDown(source, MaxUploadDimension);

        using var stream = new MemoryStream();
        var encoder = new JpegBitmapEncoder { QualityLevel = JpegQuality };
        encoder.Frames.Add(BitmapFrame.Create(scaled));
        encoder.Save(stream);
        return stream.ToArray();
    }

    public static System.Drawing.Bitmap ToBitmap(BitmapSource source)
    {
        using var stream = new MemoryStream(ToUploadBytes(source));
        stream.Position = 0;
        return new System.Drawing.Bitmap(stream);
    }

    public static void SetText(string text)
    {
        Clipboard.SetText(text);
    }

    private static BitmapSource ScaleDown(BitmapSource source, int maxDimension)
    {
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        var longestEdge = Math.Max(width, height);

        if (longestEdge <= maxDimension)
        {
            return source;
        }

        var scale = maxDimension / (double)longestEdge;
        var scaled = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        scaled.Freeze();
        return scaled;
    }
}
