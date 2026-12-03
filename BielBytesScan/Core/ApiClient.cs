using System.Net.Http.Json;
using System.Text.Json;

namespace BielBytesScan.Core;

public sealed record ApiSendSummary(int Sent, int Failed, string? Error)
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

    static ApiClient() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("BielBytesScan/1.3");

    private static async Task<string?> SendOneAsync(ScanResult item, CancellationToken ct)
    {
        if (item.Sha256.Length != 64)
            return "Relatório de teste inválido: SHA-256 fora do formato esperado.";

        var payload = new
        {
            sha256 = item.Sha256,
            name = item.Name,
            size = item.Size,
            source = "BielBytesScan"
        };

        using var response = await Http.PostAsJsonAsync(ApiConfig.ScanRoute, payload, ct);
        string body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            string detail = string.IsNullOrWhiteSpace(body) ? "" : " | " + body[..Math.Min(body.Length, 350)];
            return $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}{detail}";
        }

        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var json = JsonDocument.Parse(body);
                if (json.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (string key in new[] { "success", "ok", "accepted" })
                    {
                        if (json.RootElement.TryGetProperty(key, out var value) &&
                            value.ValueKind == JsonValueKind.False)
                            return $"API respondeu HTTP {(int)response.StatusCode}, mas {key}=false.";
                    }

                    if (json.RootElement.TryGetProperty("error", out var error) &&
                        error.ValueKind != JsonValueKind.Null &&
                        !(error.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(error.GetString())))
                        return $"API respondeu HTTP {(int)response.StatusCode} com campo error.";
                }
            }
            catch (JsonException)
            {
                // Resposta textual em HTTP 2xx é aceita como confirmação do servidor.
            }
        }

        return null;
    }

    public static async Task<ApiSendSummary> SendReportAsync(
        IReadOnlyCollection<ScanResult> report,
        Action<int, int>? progress,
        CancellationToken ct)
    {
        var items = report.Where(x => x.Sha256.Length == 64).ToArray();
        if (items.Length == 0)
            return new ApiSendSummary(0, 1, "Nenhum item válido para enviar.");

        int sent = 0, failed = 0, completed = 0;
        string? firstError = null;

        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            string? error = null;

            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    error = await SendOneAsync(item, ct);
                    if (error == null) break;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    error = $"{ex.GetType().Name}: {ex.Message}";
                }

                if (attempt == 1) await Task.Delay(700, ct);
            }

            if (error == null) sent++;
            else
            {
                failed++;
                firstError ??= error;
            }

            progress?.Invoke(++completed, items.Length);
        }

        var summary = new ApiSendSummary(sent, failed, firstError);
        if (!summary.Success) WriteDiagnostic(summary);
        return summary;
    }

    private static void WriteDiagnostic(ApiSendSummary summary)
    {
        try
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BielBytesScan");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "last-api-test.txt");
            File.WriteAllText(path,
                $"Data: {DateTimeOffset.Now:O}{Environment.NewLine}" +
                $"Destino: {ApiConfig.BaseUrl}{ApiConfig.ScanRoute}{Environment.NewLine}" +
                $"Enviados: {summary.Sent}{Environment.NewLine}" +
                $"Falhas: {summary.Failed}{Environment.NewLine}" +
                $"Erro: {summary.Error ?? "Não informado"}{Environment.NewLine}");
        }
        catch { }
    }
}