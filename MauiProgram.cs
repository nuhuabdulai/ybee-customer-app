using Microsoft.Maui.LifecycleEvents;

namespace YbeeShopManager;

public static class MauiProgram
{
    // Default desktop window dimensions. Kept in one place so the whole app
    // starts at a comfortable, consistent size instead of a tiny window.
    public const int DefaultWidth = 1280;
    public const int DefaultHeight = 820;
    public const int MinWidth = 1024;
    public const int MinHeight = 640;

    public static MauiApp CreateMauiApp()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            try
            {
                string crashPath = OperatingSystem.IsWindows()
                    ? @"C:\Users\Polymath\AppData\Local\Temp\opencode\maui_crash.txt"
                    : Path.Combine(FileSystem.AppDataDirectory, "maui_crash.txt");
                File.WriteAllText(crashPath, e.ExceptionObject?.ToString() ?? "unknown");
            }
            catch { }
        };

#if ANDROID || IOS
        try { SQLitePCL.Batteries_V2.Init(); } catch { /* SQLite init is best-effort; cache failures degrade to live data */ }
#endif

        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

#if WINDOWS
        builder.ConfigureLifecycleEvents(events =>
        {
            events.AddWindows(windows => windows.OnWindowCreated(window =>
            {
                try
                {
                    var appWindow = window.AppWindow;
                    appWindow.Resize(new Windows.Graphics.SizeInt32(DefaultWidth, DefaultHeight));

                    // Centre the window on the primary monitor.
                    var display = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(
                        appWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary);
                    if (display is not null)
                    {
                        var area = display.WorkArea;
                        appWindow.Move(new Windows.Graphics.PointInt32(
                            Math.Max(0, (area.Width - DefaultWidth) / 2),
                            Math.Max(0, (area.Height - DefaultHeight) / 2)));
                    }
                }
                catch
                {
                    // Sizing is cosmetic - never block startup if the API is unavailable.
                }
            }));
        });
#endif

        return builder.Build();
    }
}
