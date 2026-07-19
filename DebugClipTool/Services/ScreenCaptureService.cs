using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingSize = System.Drawing.Size;
using WpfPoint = System.Windows.Point;

namespace DebugClipTool.Services;

internal static class ScreenCaptureService
{
    public static async Task<BitmapSource?> CaptureRegionAsync(Window owner)
    {
        owner.Hide();
        await Task.Delay(100);

        try
        {
            var rect = await CaptureOverlayWindow.PickRegionAsync();
            if (rect is null)
            {
                return null;
            }

            using var bitmap = CaptureScreen(rect.Value);
            return ClipboardImageHelper.FromBitmap(bitmap);
        }
        finally
        {
            owner.Dispatcher.Invoke(() =>
            {
                owner.Visibility = Visibility.Visible;
                owner.Show();
                owner.Topmost = true;
                owner.Activate();
            });
        }
    }

    public static async Task<bool> CaptureRegionToClipboardAsync(Window owner)
    {
        var source = await CaptureRegionAsync(owner);
        if (source is null)
        {
            return false;
        }

        ClipboardImageHelper.SetImage(source);
        return true;
    }

    private static DrawingBitmap CaptureScreen(Int32Rect rect)
    {
        var bitmap = new DrawingBitmap(rect.Width, rect.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = System.Drawing.Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(rect.X, rect.Y, 0, 0, new DrawingSize(rect.Width, rect.Height), System.Drawing.CopyPixelOperation.SourceCopy);
        return bitmap;
    }
}

internal sealed class CaptureOverlayWindow : Window
{
    private readonly Canvas _canvas = new();
    private readonly System.Windows.Shapes.Rectangle _selection = new()
    {
        Stroke = System.Windows.Media.Brushes.DeepSkyBlue,
        StrokeThickness = 2,
        Fill = System.Windows.Media.Brushes.Transparent,
        Visibility = Visibility.Collapsed,
    };

    private WpfPoint _start;
    private bool _dragging;
    private TaskCompletionSource<Int32Rect?>? _completion;

    public CaptureOverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(96, 0, 0, 0));
        ShowInTaskbar = false;
        Topmost = true;
        Cursor = Cursors.Cross;
        Focusable = true;

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        _canvas.Children.Add(_selection);
        Content = _canvas;

        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        KeyDown += OnKeyDown;
    }

    public static Task<Int32Rect?> PickRegionAsync()
    {
        var overlay = new CaptureOverlayWindow();
        overlay._completion = new TaskCompletionSource<Int32Rect?>(TaskCreationOptions.RunContinuationsAsynchronously);
        overlay.Show();
        overlay.Activate();
        overlay.Focus();
        return overlay._completion.Task;
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _start = e.GetPosition(this);
        _dragging = true;
        CaptureMouse();
        Canvas.SetLeft(_selection, _start.X);
        Canvas.SetTop(_selection, _start.Y);
        _selection.Width = 0;
        _selection.Height = 0;
        _selection.Visibility = Visibility.Visible;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        var current = e.GetPosition(this);
        var x = Math.Min(_start.X, current.X);
        var y = Math.Min(_start.Y, current.Y);
        var w = Math.Abs(current.X - _start.X);
        var h = Math.Abs(current.Y - _start.Y);

        Canvas.SetLeft(_selection, x);
        Canvas.SetTop(_selection, y);
        _selection.Width = w;
        _selection.Height = h;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        _dragging = false;
        ReleaseMouseCapture();

        var left = Canvas.GetLeft(_selection);
        var top = Canvas.GetTop(_selection);
        var width = _selection.Width;
        var height = _selection.Height;

        if (width < 4 || height < 4)
        {
            Complete(null);
            return;
        }

        var screenX = (int)Math.Round(Left + left);
        var screenY = (int)Math.Round(Top + top);
        var screenW = (int)Math.Round(width);
        var screenH = (int)Math.Round(height);
        Complete(new Int32Rect(screenX, screenY, screenW, screenH));
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Complete(null);
        }
    }

    private void Complete(Int32Rect? rect)
    {
        if (_completion is null || _completion.Task.IsCompleted)
        {
            return;
        }

        _completion.TrySetResult(rect);
        Close();
    }
}
