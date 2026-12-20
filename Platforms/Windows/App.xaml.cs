using Microsoft.UI.Xaml;

namespace YbeeShopManager.WinUI;

/// <summary>
/// WinUI application entry point for the MAUI app.
/// </summary>
public partial class App : MauiWinUIApplication
{
    public App()
    {
        this.UnhandledException += (_, e) =>
        {
            try
            {
                File.WriteAllText(@"C:\Users\Polymath\AppData\Local\Temp\opencode\maui_crash_winui.txt",
                    e.Exception.ToString());
            }
            catch { }
        };
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
