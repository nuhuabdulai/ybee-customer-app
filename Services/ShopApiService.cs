using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using YbeeShopManager.Models;

namespace YbeeShopManager;

public sealed class ApiAuthException : Exception
{
    public ApiAuthException(string message) : base(message) { }
}

public sealed class ShopApiService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly CookieContainer _cookies = new();

    public string BaseUrl { get; }

    public ShopApiService(string baseUrl)
    {
        BaseUrl = baseUrl.TrimEnd('/');
        _http = new HttpClient(new HttpClientHandler
        {
            CookieContainer = _cookies,
            UseCookies = true,
            AllowAutoRedirect = false
        })
        {
            BaseAddress = new Uri(BaseUrl),
            Timeout = TimeSpan.FromSeconds(30)
        };
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<bool> LoginAsync(string user, string pass)
    {
        var response = await _http.PostAsJsonAsync(
            "/shop/api/admin/login", new { user, pass }, JsonOpts);
        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.TooManyRequests)
            return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task LogoutAsync()
    {
        try { await _http.PostAsync("/shop/api/admin/logout", null); }
        catch { /* best effort */ }
        _cookies.GetCookies(new Uri(BaseUrl)).Clear();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        for (int attempt = 0; ; attempt++)
        {
            HttpRequestMessage req = new(method, "/shop/api" + path);
            if (method == HttpMethod.Get)
                req.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
            if (body is not null)
                req.Content = JsonContent.Create(body, options: JsonOpts);
            try
            {
                var response = await _http.SendAsync(req);
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    throw new ApiAuthException("Session expired. Please sign in again.");
                return response;
            }
            catch (Exception ex) when (method == HttpMethod.Get && attempt == 0 &&
                                       ex is HttpRequestException or TaskCanceledException)
            {
                await Task.Delay(1200);
            }
        }
    }

    private async Task<T> GetAsync<T>(string path)
    {
        var response = await SendAsync(HttpMethod.Get, path);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<T>(JsonOpts);
        return result ?? throw new InvalidOperationException("Empty response from server.");
    }

    private async Task WriteAsync(HttpMethod method, string path, object body)
    {
        var response = await SendAsync(method, path, body);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadFromJsonAsync<ApiError>(JsonOpts);
            throw new InvalidOperationException(err?.Error ?? $"Request failed ({(int)response.StatusCode})");
        }
    }

    public Task<List<ShopItem>> GetItemsAsync() => GetListAsync<ShopItem>("/admin/items", "items");
    public Task<List<ShopPrice>> GetPricesAsync() => GetListAsync<ShopPrice>("/admin/prices", "prices");
    public async Task<List<ShopJob>> GetJobsAsync()
    {
        var response = await SendAsync(HttpMethod.Get, "/admin/jobs");
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var result = new List<ShopJob>();
        if (!doc.RootElement.TryGetProperty("jobs", out var node)) return result;
        if (node.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in node.EnumerateObject())
            {
                var job = prop.Value.Deserialize<ShopJob>(JsonOpts);
                if (job is null) continue;
                if (string.IsNullOrEmpty(job.code)) job.code = prop.Name;
                result.Add(job);
            }
        }
        else if (node.ValueKind == JsonValueKind.Array)
        {
            result.AddRange(node.Deserialize<List<ShopJob>>(JsonOpts) ?? new List<ShopJob>());
        }
        return result;
    }
    public Task<List<ShopOrder>> GetOrdersAsync() => GetListAsync<ShopOrder>("/admin/orders", "orders");
    public Task<List<ShopSeller>> GetSellersAsync() => GetListAsync<ShopSeller>("/admin/sellers", "sellers");
    public Task<ShopSummary> GetSummaryAsync() => GetAsync<ShopSummary>("/admin/summary");

    private async Task<List<T>> GetListAsync<T>(string path, string key)
    {
        var response = await SendAsync(HttpMethod.Get, path);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!doc.RootElement.TryGetProperty(key, out var arr))
            return new List<T>();
        return arr.Deserialize<List<T>>(JsonOpts) ?? new List<T>();
    }

    public Task SaveItemAsync(string? id, object body) => SaveAsync("items", id, body);
    public Task SavePriceAsync(string? id, object body) => SaveAsync("prices", id, body);
    public Task SaveJobAsync(string? id, object body) => SaveAsync("jobs", id, body);

    private async Task SaveAsync(string entity, string? id, object body)
    {
        var path = string.IsNullOrEmpty(id)
            ? $"/admin/{entity}"
            : $"/admin/{entity}/{Uri.EscapeDataString(id)}";
        await WriteAsync(string.IsNullOrEmpty(id) ? HttpMethod.Post : HttpMethod.Put, path, body);
    }

    public Task DeleteItemAsync(string id) => DeleteAsync("items", id);
    public Task DeletePriceAsync(string id) => DeleteAsync("prices", id);
    public Task DeleteJobAsync(string id) => DeleteAsync("jobs", id);
    public Task DeleteOrderAsync(string id) => DeleteAsync("orders", id);

    private async Task DeleteAsync(string entity, string id)
    {
        var response = await SendAsync(HttpMethod.Delete, $"/admin/{entity}/{Uri.EscapeDataString(id)}");
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Delete failed ({(int)response.StatusCode})");
    }

    public async Task<string> UploadImageAsync(Stream stream, string fileName)
    {
        using var content = new MultipartFormDataContent();
        using var fileContent = new StreamContent(stream);
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var mime = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".avif" => "image/avif",
            _ => "application/octet-stream"
        };
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(mime);
        content.Add(fileContent, "file", Path.GetFileName(fileName));

        var response = await _http.PostAsync("/shop/api/admin/upload", content);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadFromJsonAsync<ApiError>(JsonOpts);
            throw new InvalidOperationException(err?.Error ?? $"Upload failed ({(int)response.StatusCode})");
        }
        var result = await response.Content.ReadFromJsonAsync<UploadResponse>(JsonOpts);
        if (result?.Ok != true || string.IsNullOrEmpty(result.Url))
            throw new InvalidOperationException("Upload did not return an image URL.");
        return result.Url!;
    }

    // ---- Public customer endpoints ----
    public Task<List<ShopItem>> GetPublicItemsAsync() => GetListAsync<ShopItem>("/items", "items");
    public Task<List<ShopPrice>> GetPublicPricesAsync() => GetListAsync<ShopPrice>("/prices", "prices");

    public async Task<BookResponse> BookRepairAsync(object body)
    {
        var response = await SendAsync(HttpMethod.Post, "/book", body);
        var result = await response.Content.ReadFromJsonAsync<BookResponse>(JsonOpts);
        if (result is null) throw new InvalidOperationException("Booking response was empty.");
        if (!response.IsSuccessStatusCode && string.IsNullOrEmpty(result.Error))
            throw new InvalidOperationException($"Booking failed ({(int)response.StatusCode})");
        return result;
    }

    public async Task<TrackResponse> TrackJobAsync(string code, string phone4)
    {
        var path = "/track/" + Uri.EscapeDataString(code);
        if (!string.IsNullOrWhiteSpace(phone4))
            path += "?phone4=" + Uri.EscapeDataString(phone4);
        var response = await SendAsync(HttpMethod.Get, path);
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            return new TrackResponse { job = new TrackJob { status = "PROTECTED" } };
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TrackResponse>(JsonOpts)
               ?? new TrackResponse();
    }

    /// <summary>Phase 9: booking history by full phone number (newest first).</summary>
    public async Task<List<TrackJob>> GetJobsByPhoneAsync(string phone)
    {
        var response = await SendAsync(HttpMethod.Get,
            "/jobs-by-phone?phone=" + Uri.EscapeDataString(phone.Trim()));
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!doc.RootElement.TryGetProperty("jobs", out var arr))
            return new List<TrackJob>();
        return arr.Deserialize<List<TrackJob>>(JsonOpts) ?? new List<TrackJob>();
    }

    // ---- Reviews (Phase 11): submit lands pending; list shows approved only ----
    public async Task<BookResponse> SubmitReviewAsync(object body)
    {
        var response = await SendAsync(HttpMethod.Post, "/reviews", body);
        var result = await response.Content.ReadFromJsonAsync<BookResponse>(JsonOpts);
        if (result is null) throw new InvalidOperationException("Review response was empty.");
        if (!response.IsSuccessStatusCode && string.IsNullOrEmpty(result.Error))
            throw new InvalidOperationException($"Review failed ({(int)response.StatusCode})");
        return result;
    }

    public Task<List<ShopReview>> GetPublicReviewsAsync() => GetListAsync<ShopReview>("/reviews", "reviews");

    public Task<ServerInfo> GetServerAsync() => GetAsync<ServerInfo>("/admin/server?fresh=1");
    public Task<VisitorStats> GetVisitorsAsync() => GetAsync<VisitorStats>("/admin/visitors");
    public Task<MaintenanceState> GetMaintenanceAsync() => GetAsync<MaintenanceState>("/admin/maintenance");

    public async Task SetMaintenanceAsync(bool on)
    {
        await WriteAsync(HttpMethod.Put, "/admin/maintenance", new { on });
    }

    public async Task ChangePasswordAsync(string current, string next)
    {
        var response = await SendAsync(HttpMethod.Post, "/admin/password", new { current, next });
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadFromJsonAsync<ApiError>(JsonOpts);
            throw new InvalidOperationException(err?.Error ?? "Password change failed.");
        }
    }

    public Task CreateSellerAsync(object body) => WriteAsync(HttpMethod.Post, "/admin/sellers", body);
    public Task UpdateSellerAsync(string username, object body) =>
        WriteAsync(HttpMethod.Put, $"/admin/sellers/{Uri.EscapeDataString(username)}", body);
    public Task DeleteSellerAsync(string username) => DeleteAsync("sellers", username);

    public Task SetJobStatusAsync(string code, string status) =>
        WriteAsync(HttpMethod.Put, $"/admin/jobs/{Uri.EscapeDataString(code)}", new { status });

    public Task SetOrderStatusAsync(string code, string status) =>
        WriteAsync(HttpMethod.Put, $"/admin/orders/{Uri.EscapeDataString(code)}", new { status });
}
