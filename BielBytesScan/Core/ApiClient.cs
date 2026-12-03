using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace BielBytesScan.Core;

public sealed record ApiSendSummary(int Sent, int Failed, string? Error)
{
    public bool Success => Failed == 0 && Sent > 0;
}

public static class ApiClient
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(ApiConfig.TimeoutSeconds) };

    public static async Task<ApiSendSummary> SendReportAsync(
        IReadOnlyCollection<ScanResult> report,
        Action<int, int>? progress,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(ApiConfig.ApiKey))
            return new ApiSendSummary(0, 1, "SCAN_API_KEY não configurada no ambiente do Windows.");

        var items = report.Take(4000).ToArray();
        var started = DateTimeOffset.UtcNow;
        var findings = items.Select(item => new
        {
            type = item.Kind,
            indicator = item.Name,
            severity = item.Score >= 50 ? "high" : item.Score >= 20 ? "review" : "info",
            note = $"path={item.Path}; size={item.Size}; sha256={item.Sha256}; pid={item.Pid?.ToString() ?? "n/a"}; verdict={item.VerdictText}; error={item.Error ?? "none"}"
        }).ToArray();

        var payload = new
        {
            sessionCode = Guid.NewGuid().ToString("N"),
            deviceLabel = Environment.MachineName,
            computerName = Environment.MachineName,
            username = Environment.UserName,
            status = items.Any(x => x.Score >= 50) ? "threats_found" : items.Any(x => x.Score >= 20) ? "review" : "completed",
            summary = $"items={report.Count}; included={items.Length}; filesHashed={items.Count(x => x.Sha256.Length == 64)}; processes={items.Count(x => x.Kind == "PROCESS")}; dllModules={items.Count(x => x.Kind == "DLL_MODULE")}; accessErrors={items.Count(x => x.Error != null)}",
            startTime = started.ToString("O"),
            endTime = DateTimeOffset.UtcNow.ToString("O"),
            durationSeconds = 0,
            stats = new
            {
                filesEnumerated = report.Count,
                filesHashed = items.Count(x => x.Sha256.Length == 64),
                processes = items.Count(x => x.Kind == "PROCESS"),
                modules = items.Count(x => x.Kind == "DLL_MODULE"),
                suspicious = items.Count(x => x.Score >= 20),
                high = items.Count(x => x.Score >= 50),
                errors = items.Count(x => x.Error != null)
            },
            findings
        };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, ApiConfig.BaseUrl.TrimEnd('/') + ApiConfig.ScanRoute);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiConfig.ApiKey);
            request.Content = JsonContent.Create(payload);
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            string body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
                return new ApiSendSummary(0, 1, $"HTTP {(int)response.StatusCode}: {body[..Math.Min(body.Length, 250)]}");

            using var json = JsonDocument.Parse(body);
            if (!json.RootElement.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.True ||
                !json.RootElement.TryGetProperty("id", out _))
                return new ApiSendSummary(0, 1, "A API não confirmou o recebimento do relatório.");

            progress?.Invoke(1, 1);
            return new ApiSendSummary(1, 0, null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            return new ApiSendSummary(0, 1, ex.GetType().Name + ": " + ex.Message);
        }
    }
}