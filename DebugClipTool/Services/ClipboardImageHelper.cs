using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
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

    public static void SetImage(BitmapSource source)
    {
        Clipboard.SetImage(source);
    }

    public static BitmapSource FromBitmap(System.Drawing.Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
        stream.Position = 0;

        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        frame.Freeze();
        return frame;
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

/// <summary>
/// Excludes this window from Win+Shift+S, Snipping Tool, and WGC screen capture.
/// Requires Windows 10 2004+ (build 19041).
/// </summary>
internal static class WindowCaptureExclusion
{
    private const uint WdaNone = 0x00000000;
    private const uint WdaExcludeFromCapture = 0x00000011;

    [DllImport("user32.dll")]
    private static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint dwAffinity);

    public static bool TryExcludeFromCapture(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == nint.Zero)
        {
            return false;
        }

        return SetWindowDisplayAffinity(handle, WdaExcludeFromCapture);
    }

    public static void ClearExclusion(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == nint.Zero)
        {
            return;
        }

        SetWindowDisplayAffinity(handle, WdaNone);
    }
}
