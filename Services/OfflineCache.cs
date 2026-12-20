using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Maui.Storage;

namespace YbeeShopManager;

/// <summary>
/// Phase 5 offline tolerance, upgraded in Phase 14 to SQLite:
/// last-good snapshots are stored as JSON blobs in a local SQLite database
/// (`ybee_cache.db`, table `kv_store`) instead of loose JSON files.
/// The public API is unchanged, so pages did not need to change.
/// On first run after the upgrade, any legacy JSON files
/// (`cache_*.json`, `pending_bookings.json`, `my_jobs.json`) are imported
/// into the database once and then ignored (left on disk as a backup).
/// All operations are best-effort: failures return defaults, never throw.
/// </summary>
public static class OfflineCache
{
    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly object Gate = new();
    private static bool _migrated;

    private static string DbPath => Path.Combine(FileSystem.AppDataDirectory, "ybee_cache.db");

    private static SqliteConnection Open()
    {
        Directory.CreateDirectory(FileSystem.AppDataDirectory);
        var conn = new SqliteConnection($"Data Source={DbPath}");
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS kv_store (key TEXT PRIMARY KEY, value TEXT NOT NULL);";
        cmd.ExecuteNonQuery();
        return conn;
    }

    /// <summary>One-time import of the pre-SQLite JSON files (best-effort).</summary>
    private static void EnsureMigrated()
    {
        if (_migrated) return;
        _migrated = true;
        try
        {
            lock (Gate)
            {
                using var conn = Open();
                if (KvCount(conn) > 0) return;

                void Import(string key, string fileName)
                {
                    string path = Path.Combine(FileSystem.AppDataDirectory, fileName);
                    if (!File.Exists(path)) return;
                    string text = File.ReadAllText(path);
                    if (string.IsNullOrWhiteSpace(text)) return;
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = "INSERT OR REPLACE INTO kv_store(key, value) VALUES($k, $v);";
                    cmd.Parameters.AddWithValue("$k", key);
                    cmd.Parameters.AddWithValue("$v", text);
                    cmd.ExecuteNonQuery();
                }

                Import("items_shop", "cache_items_shop.json");
                Import("items_deals", "cache_items_deals.json");
                Import("prices", "cache_prices.json");
                Import("pending_bookings", "pending_bookings.json");
                Import("my_jobs", "my_jobs.json");
            }
        }
        catch { /* migration is best-effort; fresh caches will repopulate */ }
    }

    private static int KvCount(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM kv_store;";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private static string? ReadRaw(string key)
    {
        EnsureMigrated();
        lock (Gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT value FROM kv_store WHERE key = $k;";
            cmd.Parameters.AddWithValue("$k", key);
            return cmd.ExecuteScalar() as string;
        }
    }

    private static void WriteRaw(string key, string value)
    {
        EnsureMigrated();
        lock (Gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT OR REPLACE INTO kv_store(key, value) VALUES($k, $v);";
            cmd.Parameters.AddWithValue("$k", key);
            cmd.Parameters.AddWithValue("$v", value);
            cmd.ExecuteNonQuery();
        }
    }

    public static void Save<T>(string key, T value)
    {
        try { WriteRaw(key, JsonSerializer.Serialize(value, JsonOpts)); }
        catch { /* cache is best-effort */ }
    }

    public static T? Load<T>(string key)
    {
        try
        {
            string? text = ReadRaw(key);
            if (string.IsNullOrWhiteSpace(text)) return default;
            return JsonSerializer.Deserialize<T>(text, JsonOpts);
        }
        catch { return default; }
    }

    // ---- Pending booking queue (sent automatically when back online) ----

    public static List<string> LoadBookingQueue()
    {
        try
        {
            string? text = ReadRaw("pending_bookings");
            if (string.IsNullOrWhiteSpace(text)) return new List<string>();
            return JsonSerializer.Deserialize<List<string>>(text, JsonOpts) ?? new List<string>();
        }
        catch { return new List<string>(); }
    }

    public static void SaveBookingQueue(List<string> payloads)
    {
        try { WriteRaw("pending_bookings", JsonSerializer.Serialize(payloads, JsonOpts)); }
        catch { /* queue persistence is best-effort */ }
    }

    public static void EnqueueBooking(string payloadJson)
    {
        var queue = LoadBookingQueue();
        queue.Add(payloadJson);
        SaveBookingQueue(queue);
    }

    // ---- Saved jobs on this device (history + ready alerts) ----

    public static List<SavedJob> LoadMyJobs()
    {
        try
        {
            string? text = ReadRaw("my_jobs");
            if (string.IsNullOrWhiteSpace(text)) return new List<SavedJob>();
            return JsonSerializer.Deserialize<List<SavedJob>>(text, JsonOpts) ?? new List<SavedJob>();
        }
        catch { return new List<SavedJob>(); }
    }

    public static void SaveMyJobs(List<SavedJob> jobs)
    {
        try { WriteRaw("my_jobs", JsonSerializer.Serialize(jobs, JsonOpts)); }
        catch { /* best-effort */ }
    }

    /// <summary>Remember a job on this device (newest first, de-duplicated by code).</summary>
    public static void RememberJob(string code, string? phone, string? device)
    {
        code = code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) return;
        var jobs = LoadMyJobs();
        jobs.RemoveAll(j => string.Equals(j.Code, code, StringComparison.OrdinalIgnoreCase));
        string digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        jobs.Insert(0, new SavedJob
        {
            Code = code,
            Phone4 = digits.Length >= 4 ? digits[^4..] : digits,
            Device = device ?? "",
            SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
        });
        SaveMyJobs(jobs.Take(20).ToList());
    }

    public static void MarkReadyNotified(string code)
    {
        var jobs = LoadMyJobs();
        foreach (var j in jobs)
            if (string.Equals(j.Code, code, StringComparison.OrdinalIgnoreCase)) j.ReadyNotified = true;
        SaveMyJobs(jobs);
    }

    public static string Last4Of(string? phone)
    {
        string digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        return digits.Length >= 4 ? digits[^4..] : digits;
    }
}

public sealed class SavedJob
{
    public string Code { get; set; } = "";
    public string Phone4 { get; set; } = "";
    public string Device { get; set; } = "";
    public string Status { get; set; } = "";
    public bool ReadyNotified { get; set; }
    public string SavedAt { get; set; } = "";
}
