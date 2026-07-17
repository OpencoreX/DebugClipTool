using System.Windows;
using System.Windows.Threading;
using DebugClipTool.Services;
using Wpf.Ui.Controls;

namespace DebugClipTool;

public partial class MainWindow : FluentWindow
{
    private readonly OcrService _ocrService = new();
    private readonly IImageUploadService _uploadService;
    private bool _isBusy;

    public MainWindow()
    {
        InitializeComponent();

        var settings = AppSettingsLoader.Load();
        _uploadService = ImageUploadServiceFactory.Create(settings);

        Left = SystemParameters.WorkArea.Width - Width - 16;
        Top = SystemParameters.WorkArea.Height - Height - 16;

        SetReadyStatus();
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
                SetStatus("No image in clipboard. Use Win+Shift+S first.");
                return;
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
                SetStatus("No image in clipboard. Use Win+Shift+S first.");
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
               || text.StartsWith("Uploading", StringComparison.Ordinal);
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
        StatusIcon.Symbol = Enum.Parse<SymbolRegular>(iconSymbol);
    }

    protected override void OnClosed(EventArgs e)
    {
        _ocrService.Dispose();
        base.OnClosed(e);
    }
}
