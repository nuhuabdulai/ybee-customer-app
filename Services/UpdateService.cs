using System.Diagnostics;
using System.Text.Json;

namespace YbeeShopManager.Services;

public sealed class AppUpdate
{
    public string version { get; set; } = "";
    public string url { get; set; } = "";
    public string notes { get; set; } = "";
}

public sealed class UpdateService
{
    public const string CurrentVersion = "1.5.0";
    private const string ManifestUrl = "https://ybndp.com/downloads/version.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<AppUpdate?> CheckAsync()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        var json = await http.GetStringAsync(ManifestUrl);
        return JsonSerializer.Deserialize<AppUpdate>(json, Json);
    }

    public static bool IsNewer(AppUpdate? update)
    {
        if (update is null || string.IsNullOrWhiteSpace(update.version)) return false;
        return Version.TryParse(update.version, out var latest) &&
               Version.TryParse(CurrentVersion, out var current) &&
               latest > current;
    }

    public async Task<string> DownloadAsync(AppUpdate update)
    {
        if (string.IsNullOrWhiteSpace(update.url))
            throw new InvalidOperationException("No download URL was provided by the server.");

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        var path = Path.Combine(FileSystem.CacheDirectory, "YbeeCustomer_Setup.exe");
        using var stream = await http.GetStreamAsync(update.url);
        using var file = File.Create(path);
        await stream.CopyToAsync(file);
        return path;
    }

    public static void Install(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
