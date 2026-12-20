using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Maui.ApplicationModel;

namespace YbeeShopManager;

public partial class App : Application
{
    [DllImport("user32.dll")]
    private static extern bool MoveWindow(IntPtr hWnd, int x, int y, int width, int height, bool repaint);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    public static ShopApiService Api { get; set; } =
        new(Preferences.Get("ybndp_server", "https://ybndp.com"));

    public App()
    {
        try
        {
            InitializeComponent();
            Views.Theme.ApplySavedTheme();
            MainPage = new Views.CustomerMainPage();
            _ = SetDefaultWindowSizeAsync();
        }
        catch (Exception ex)
        {
            File.WriteAllText(@"C:\Users\Polymath\AppData\Local\Temp\opencode\maui_crash.txt", ex.ToString());
            throw;
        }
    }

    private static async Task SetDefaultWindowSizeAsync()
    {
        await Task.Delay(1800);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var handle = Process.GetCurrentProcess().MainWindowHandle;
            if (handle == IntPtr.Zero) return;
            ShowWindow(handle, 9);      // SW_RESTORE
            MoveWindow(handle, 80, 60, 1280, 820, true);
        });
    }
}
