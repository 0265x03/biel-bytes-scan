using System.Security.Cryptography;
using System.Text;

namespace BielBytesScan.Core;

/// <summary>
/// Teste mínimo da integração: cria um único registro sintético e envia à API.
/// Não percorre discos, pastas ou processos.
/// </summary>
public static class SystemScanner
{
    public static Task<List<ScanResult>> RunAsync(
        Action<ScanProgress> onProgress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        onProgress(new ScanProgress(0, 0, "MEMORY"));

        // Identificador diferente em cada execução para localizar o teste no painel.
        string runId = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss");
        byte[] marker = Encoding.UTF8.GetBytes("BIEL_BYTES_API_TEST|" + runId);
        string sha256 = Convert.ToHexString(SHA256.HashData(marker)).ToLowerInvariant();

        var report = new List<ScanResult>
        {
            new()
            {
                Name = "BIEL_BYTES_API_TEST_" + runId + ".txt",
                Kind = "TESTE_API",
                Size = marker.Length,
                Sha256 = sha256,
                Path = "TESTE SINTÉTICO",
                ApiStatus = "AGUARDANDO ENVIO"
            }
        };

        cancellationToken.ThrowIfCancellationRequested();
        onProgress(new ScanProgress(1, 0, "REPORT"));
        return Task.FromResult(report);
    }
}