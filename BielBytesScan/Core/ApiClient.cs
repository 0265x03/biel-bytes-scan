using System.Net;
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
        var key = ApiConfig.ApiKey;
        if (string.IsNullOrWhiteSpace(key))
            return Fail("Chave ausente: crie scan.config ao lado do executável com SCAN_API_KEY=SUA_CHAVE ou configure a variável de ambiente.");

        var items = report.Take(4000).ToArray();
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
            status = items.Any(x => x.Score >= 50) ? "threats_found" : items.Any(x => x.Score >= 20) ? "review" : "completed",
            summary = $"items={report.Count}; included={items.Length}; filesHashed={items.Count(x => x.Sha256.Length == 64)}; processes={items.Count(x => x.Kind == "PROCESS")}; dllModules={items.Count(x => x.Kind == "DLL_MODULE")}; accessErrors={items.Count(x => x.Error != null)}",
            findings
        };

        Exception? lastException = null;
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, ApiConfig.BaseUrl.TrimEnd('/') + ApiConfig.ScanRoute);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                request.Content = JsonContent.Create(payload);
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                string body = await response.Content.ReadAsStringAsync(ct);

                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        using var json = JsonDocument.Parse(body);
                        if (json.RootElement.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True &&
                            json.RootElement.TryGetProperty("id", out _))
                        {
                            progress?.Invoke(1, 1);
                            return new ApiSendSummary(1, 0, null);
                        }
                        return Fail("A API respondeu sem a confirmação esperada (ok=true e id). Verifique o formato da resposta.");
                    }
                    catch (JsonException)
                    {
                        return Fail("A API respondeu com conteúdo que não é JSON válido.");
                    }
                }

                string detail = $"HTTP {(int)response.StatusCode} ({response.StatusCode}): {body[..Math.Min(body.Length, 600)]}";
                if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                    return Fail(detail + " — confira se SCAN_API_KEY é exatamente a mesma chave configurada na API da Discloud.");
                if ((int)response.StatusCode < 500 && response.StatusCode != (HttpStatusCode)429)
                    return Fail(detail);
                lastException = new HttpRequestException(detail);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { lastException = ex; }

            if (attempt < 3) await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
        }

        return Fail("Não foi possível alcançar a API após 3 tentativas: " +
            (lastException is HttpRequestException ? lastException.Message : lastException?.GetType().Name ?? "erro de rede"));

        static ApiSendSummary Fail(string message)
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BielBytesScan");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "last-api-error.txt"),
                    DateTimeOffset.Now.ToString("O") + Environment.NewLine + message);
            }
            catch { }
            return new ApiSendSummary(0, 1, message);
        }
    }
}