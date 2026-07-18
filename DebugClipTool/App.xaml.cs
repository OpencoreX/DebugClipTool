using System.Configuration;
using System.Data;
using System.Windows;
using DebugClipTool.Services;

namespace DebugClipTool;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _ = WarmupTessDataAsync();
    }

    private static async Task WarmupTessDataAsync()
    {
        try
        {
            await TessDataEnsurer.EnsureEnglishAsync();
        }
        catch
        {
            // OCR button will retry; do not block or modal-dialog the UI on startup.
        }
    }
}

