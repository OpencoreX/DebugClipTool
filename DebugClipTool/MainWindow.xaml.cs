using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DebugClipTool.Services;
using Wpf.Ui.Controls;

namespace DebugClipTool;

public partial class MainWindow : FluentWindow
{
    private const int HotkeyIdCapture = 0xD071;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint VkD = 0x44;
    private const int WmHotkey = 0x0312;

    private readonly OcrService _ocrService = new();
    private readonly IImageUploadService _uploadService;
    private bool _isBusy;
    private HwndSource? _hwndSource;

    public MainWindow()
    {
        InitializeComponent();

        var settings = AppSettingsLoader.Load();
        _uploadService = ImageUploadServiceFactory.Create(settings);

        PositionBottomRight();
        Loaded += OnMainWindowLoaded;
        SetReadyStatus();
    }

    private void OnMainWindowLoaded(object sender, RoutedEventArgs e)
    {
        PositionBottomRight();
        EnsureOnScreen();
        Visibility = Visibility.Visible;
        Show();
        Activate();
        Topmost = true;
    }

    private void PositionBottomRight()
    {
        var area = SystemParameters.WorkArea;
        var w = double.IsNaN(Width) || Width <= 0 ? 392 : Width;
        var h = double.IsNaN(Height) || Height <= 0 ? 480 : Height;

        Left = area.Right - w - 16;
        Top = area.Bottom - h - 16;
        Left = Math.Max(area.Left, Left);
        Top = Math.Max(area.Top, Top);
    }

    private void EnsureOnScreen()
    {
        var area = SystemParameters.WorkArea;
        var w = ActualWidth > 0 ? ActualWidth : Width;
        var h = ActualHeight > 0 ? ActualHeight : Height;

        if (Left + w <= area.Left || Left >= area.Right || Top + h <= area.Top || Top >= area.Bottom)
        {
            Left = area.Left + (area.Width - w) / 2;
            Top = area.Top + (area.Height - h) / 2;
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwndSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _hwndSource.AddHook(WndProc);
        RegisterHotKey(_hwndSource.Handle, HotkeyIdCapture, ModControl | ModShift, VkD);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyIdCapture)
        {
            _ = CaptureRegionAsync();
            handled = true;
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private async void CaptureButton_Click(object sender, RoutedEventArgs e)
    {
        await CaptureRegionAsync();
    }

    private async Task CaptureRegionAsync()
    {
        if (_isBusy)
        {
            return;
        }

        try
        {
            SetBusy(true, "Drag to select region (Esc = cancel)...");
            var image = await ScreenCaptureService.CaptureRegionAsync(this);
            if (image is null)
            {
                SetReadyStatus();
                return;
            }

            SetStatus($"Uploading ({_uploadService.ProviderName})...");

            var imageBytes = ClipboardImageHelper.ToUploadBytes(image);
            var url = await _uploadService.UploadImageAsync(imageBytes);

            await SetClipboardTextAsync(url);
            SetStatus("Link Copied!", "CheckmarkCircle24");
        }
        catch (Exception ex)
        {
            SetStatus($"Capture/upload error: {UploadHttp.FormatException(ex)}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void GrabErrorButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        try
        {
            SetBusy(true, "Reading clipboard...");

            var image = ClipboardImageHelper.TryGetImageFromClipboard();
            if (image is null)
            {
                SetStatus("No image in clipboard. Click Capture Region first.");
                return;
            }

            if (!_ocrService.IsTessDataAvailable())
            {
                SetStatus("Downloading OCR data...");
                await TessDataEnsurer.EnsureEnglishAsync();
            }

            if (!_ocrService.IsTessDataAvailable())
            {
                SetStatus("Missing tessdata/eng.traineddata.");
                return;
            }

            SetStatus("Running OCR...");

            using var bitmap = ClipboardImageHelper.ToBitmap(image);
            var text = await Task.Run(() => _ocrService.ExtractText(bitmap));

            if (string.IsNullOrWhiteSpace(text))
            {
                SetStatus("No text found in image.");
                return;
            }

            ClipboardImageHelper.SetText(text);
            SetStatus("Text Copied!", "CheckmarkCircle24");
        }
        catch (Exception ex)
        {
            SetStatus($"OCR error: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void GetImageLinkButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        try
        {
            SetBusy(true, "Reading clipboard...");

            var image = ClipboardImageHelper.TryGetImageFromClipboard();
            if (image is null)
            {
                SetStatus("No image in clipboard. Click Capture Region first.");
                return;
            }

            SetStatus($"Uploading ({_uploadService.ProviderName})...");

            var imageBytes = ClipboardImageHelper.ToUploadBytes(image);
            var url = await _uploadService.UploadImageAsync(imageBytes);

            await SetClipboardTextAsync(url);
            SetStatus("Link Copied!", "CheckmarkCircle24");
        }
        catch (Exception ex)
        {
            SetStatus($"Upload error: {UploadHttp.FormatException(ex)}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy, string? statusWhileBusy = null)
    {
        _isBusy = busy;
        CaptureButton.IsEnabled = !busy;
        GrabErrorButton.IsEnabled = !busy;
        GetImageLinkButton.IsEnabled = !busy;

        if (busy && statusWhileBusy is not null)
        {
            SetStatus(statusWhileBusy);
        }
        else if (!busy && IsTransientStatus(StatusText.Text))
        {
            SetReadyStatus();
        }
    }

    private void SetReadyStatus()
    {
        SetStatus($"Ready ({_uploadService.ProviderName})...", "Info24");
    }

    private static bool IsTransientStatus(string text)
    {
        return text.StartsWith("Reading clipboard", StringComparison.Ordinal)
               || text.StartsWith("Running OCR", StringComparison.Ordinal)
               || text.StartsWith("Uploading", StringComparison.Ordinal)
               || text.StartsWith("Drag to select", StringComparison.Ordinal)
               || text.StartsWith("Downloading OCR", StringComparison.Ordinal);
    }

    private Task SetClipboardTextAsync(string text)
    {
        if (Dispatcher.CheckAccess())
        {
            ClipboardImageHelper.SetText(text);
            return Task.CompletedTask;
        }

        return Dispatcher.InvokeAsync(() => ClipboardImageHelper.SetText(text), DispatcherPriority.Normal).Task;
    }

    private void SetStatus(string message, string iconSymbol = "Info24")
    {
        StatusText.Text = message;
        if (Enum.TryParse<SymbolRegular>(iconSymbol, out var symbol))
        {
            StatusIcon.Symbol = symbol;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_hwndSource is not null)
        {
            UnregisterHotKey(_hwndSource.Handle, HotkeyIdCapture);
            _hwndSource.RemoveHook(WndProc);
        }

        _ocrService.Dispose();
        base.OnClosed(e);
    }
}
