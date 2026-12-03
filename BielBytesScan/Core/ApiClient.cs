using System.Net.Http.Json;
using System.Text.Json;

namespace BielBytesScan.Core;

public sealed record ApiSendSummary(int Sent, int Failed)
{
    public bool Success => Failed == 0 && Sent > 0;
}

public static class ApiClient
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri(ApiConfig.BaseUrl),
        Timeout = TimeSpan.FromSeconds(ApiConfig.TimeoutSeconds)
    };

    static ApiClient() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("BielBytesScan/1.2");

    // Mantém o contrato individual já utilizado pelo serviço existente.
    private static async Task<bool> SendOneAsync(ScanResult item, CancellationToken ct)
    {
        if (item.Sha256.Length != 64) return false;
        var payload = new
        {
            sha256 = item.Sha256,
            name = item.Name,
            size = item.Size,
            source = "BielBytesScan"
        };

        using var response = await Http.PostAsJsonAsync(ApiConfig.ScanRoute, payload, ct);
        if (!response.IsSuccessStatusCode) return false;

        string body = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(body)) return true;

        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (string key in new[] { "success", "ok", "accepted" })
                {
                    if (json.RootElement.TryGetProperty(key, out var value) &&
                        value.ValueKind == JsonValueKind.False)
                        return false;
                }

                if (json.RootElement.TryGetProperty("error", out var error) &&
                    error.ValueKind != JsonValueKind.Null &&
                    !(error.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(error.GetString())))
                    return false;

                if (json.RootElement.TryGetProperty("status", out var status) &&
                    status.ValueKind == JsonValueKind.String &&
                    new[] { "error", "failed", "rejected" }.Contains(status.GetString(), StringComparer.OrdinalIgnoreCase))
                    return false;
            }
        }
        catch (JsonException) { }

        return true;
    }

    public static async Task<ApiSendSummary> SendReportAsync(
        IReadOnlyCollection<ScanResult> report,
        Action<int, int>? progress,
        CancellationToken ct)
    {
        var items = report.Where(x => x.Sha256.Length == 64).ToArray();
        if (items.Length == 0) return new ApiSendSummary(0, 1);

        int sent = 0, failed = 0, completed = 0;
        using var gate = new SemaphoreSlim(3, 3);
        var tasks = items.Select(async item =>
        {
            await gate.WaitAsync(ct);
            try
            {
                if (await SendOneAsync(item, ct)) Interlocked.Increment(ref sent);
                else Interlocked.Increment(ref failed);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch { Interlocked.Increment(ref failed); }
            finally
            {
                gate.Release();
                int done = Interlocked.Increment(ref completed);
                progress?.Invoke(done, items.Length);
            }
        }).ToArray();

        await Task.WhenAll(tasks);
        return new ApiSendSummary(sent, failed);
    }
}