using System.Net.Http.Json;
using System.Text.Json;
namespace BielBytesScan.Core;
public static class ApiClient
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(ApiConfig.BaseUrl),
        Timeout = TimeSpan.FromSeconds(ApiConfig.TimeoutSeconds)
    };
    static ApiClient() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("BielBytesScan/1.1");
    public static async Task<string> PingAsync(CancellationToken ct = default)
    {
        try { using var r = await Http.GetAsync("/", ct); return $"API ONLINE · HTTP {(int)r.StatusCode}"; }
        catch (Exception ex) { return "API OFFLINE · " + ex.Message; }
    }
    public static async Task<string> LookupAsync(ScanResult r, CancellationToken ct)
    {
        if (r.Sha256.Length != 64) return "SEM HASH";
        try
        {
            var payload = new {
                sha256 = r.Sha256, name = r.Name, size = r.Size,
                kind = r.Kind, verdict = r.VerdictText, score = r.Score,
                indicators = r.Indicators.Select(i => i.Text).ToArray(),
                pid = r.Pid, source = "BielBytesScan", scannedAt = DateTimeOffset.UtcNow
            };
            using var response = await Http.PostAsJsonAsync(ApiConfig.ScanRoute, payload, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) return $"HTTP {(int)response.StatusCode}";
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                    foreach (var key in new[] { "verdict", "status", "result", "message", "detection" })
                        if (doc.RootElement.TryGetProperty(key, out var value)) return Short(value.ToString());
            }
            catch (JsonException) { }
            return Short(string.IsNullOrWhiteSpace(body) ? "ENVIADO" : body);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return "CANCELADO"; }
        catch (Exception ex) { return "FALHA: " + Short(ex.Message); }
    }
    private static string Short(string s) => s.Replace('\r',' ').Replace('\n',' ').Trim() is var t && t.Length > 70 ? t[..70] : t;
}