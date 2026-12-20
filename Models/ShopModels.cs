using System.Text.Json.Serialization;

namespace YbeeShopManager.Models;

public sealed class ShopItem
{
    public string? id { get; set; }
    public string name { get; set; } = "";
    public string category { get; set; } = "Accessories";
    public decimal? price { get; set; }
    public decimal? oldPrice { get; set; }
    public int stock { get; set; }
    public string image { get; set; } = "";
    public string desc { get; set; } = "";
    public string fit { get; set; } = "";
    public bool active { get; set; } = true;
    public string? seller { get; set; }
    public override string ToString() => $"{name}  ·  GH¢{price}  ·  {stock} in stock";
}

public sealed class ShopPrice
{
    public string? id { get; set; }
    public string service { get; set; } = "";
    public decimal? price { get; set; }
    public string time { get; set; } = "";
    public bool active { get; set; } = true;
    public override string ToString() => $"{service}  ·  GH¢{price}  ·  {time}";
}

public sealed class ShopJob
{
    public string code { get; set; } = "";
    public string device { get; set; } = "";
    public string issue { get; set; } = "";
    public string status { get; set; } = "new";
    public string note { get; set; } = "";
    public string? name { get; set; }
    public string? phone { get; set; }
    public override string ToString() => $"{code}  ·  {device}  ·  {status}";
}

public sealed class ShopOrder
{
    public string code { get; set; } = "";
    public string name { get; set; } = "";
    public string phone { get; set; } = "";
    public string item { get; set; } = "";
    public int qty { get; set; } = 1;
    public string note { get; set; } = "";
    public string mode { get; set; } = "pickup";
    public string status { get; set; } = "new";
    public override string ToString() => $"{code}  ·  {name}  ·  {item}  ·  {status}";
}

public sealed class ShopSeller
{
    public string username { get; set; } = "";
    public string shopName { get; set; } = "";
    public string whatsapp { get; set; } = "";
    public string route { get; set; } = "owner";
    public string specialty { get; set; } = "accessories";
    public override string ToString() => $"{shopName}  ·  {username}";
}

public sealed class ShopSummary
{
    public int total { get; set; }
    public int? orders { get; set; }
    public int? jobs { get; set; }
}

public sealed class ApiError
{
    [JsonPropertyName("error")]
    public string? Error { get; set; }
}

public sealed class UploadResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

public sealed class ServerInfo
{
    public string hostname { get; set; } = "";
    public string uptimeHuman { get; set; } = "";
    public double[] load { get; set; } = Array.Empty<double>();
    public CpuInfo cpu { get; set; } = new();
    public MemInfo mem { get; set; } = new();
    public DiskInfo disk { get; set; } = new();
    public List<ServiceInfo> services { get; set; } = new();
    public List<SslInfo> ssl { get; set; } = new();
    public List<HealthInfo> health { get; set; } = new();
}

public sealed class CpuInfo { public int percent { get; set; } }
public sealed class MemInfo { public int percent { get; set; } }
public sealed class DiskInfo { public int percent { get; set; } }
public sealed class ServiceInfo
{
    public string name { get; set; } = "";
    public bool active { get; set; }
}
public sealed class SslInfo
{
    public string host { get; set; } = "";
    public int days { get; set; }
}
public sealed class HealthInfo
{
    public string name { get; set; } = "";
    public bool ok { get; set; }
}

public sealed class VisitorStats
{
    public VisitorPeriod today { get; set; } = new();
    public VisitorPeriod month { get; set; } = new();
}
public sealed class VisitorPeriod
{
    public int views { get; set; }
    public int uniques { get; set; }
    public List<CountryStat> countries { get; set; } = new();
    public List<RecentVisit> recent { get; set; } = new();
    public List<DayStat> days { get; set; } = new();
}
public sealed class DayStat
{
    public string day { get; set; } = "";
    public int uniques { get; set; }
}

public sealed class CountryStat
{
    public string code { get; set; } = "";
    public int views { get; set; }
    public int uniques { get; set; }
}
public sealed class RecentVisit
{
    public string t { get; set; } = "";
    public string path { get; set; } = "";
    public string device { get; set; } = "";
    public string ipMasked { get; set; } = "";
}

public sealed class MaintenanceState
{
    [JsonPropertyName("on")]
    public bool On { get; set; }
}

public sealed class BookResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }
    [JsonPropertyName("code")]
    public string? Code { get; set; }
    [JsonPropertyName("error")]
    public string? Error { get; set; }
}

public sealed class TrackResponse
{
    public TrackJob? job { get; set; }
}

public sealed class ShopReview
{
    public string id { get; set; } = "";
    public string name { get; set; } = "";
    public int rating { get; set; }
    public string text { get; set; } = "";
    public string status { get; set; } = "pending";
    public string created { get; set; } = "";
}

public sealed class TrackJob
{
    public string code { get; set; } = "";
    public string device { get; set; } = "";
    public string issue { get; set; } = "";
    public string status { get; set; } = "";
    public string day { get; set; } = "";
    public string time { get; set; } = "";
    public bool pickup { get; set; }
    public string note { get; set; } = "";
}
