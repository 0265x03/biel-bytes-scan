namespace BielBytesScan.Core;

public sealed record ScanProgress(long Files, int Drives, string Stage);

/// <summary>Modo rápido de teste: executável atual + até quatro processos acessíveis.</summary>
public static class SystemScanner
{
    public static async Task<List<ScanResult>> RunAsync(
        Action<ScanProgress> onProgress,
        CancellationToken cancellationToken)
    {
        var report = new List<ScanResult>();
        var seenHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long completed = 0;

        cancellationToken.ThrowIfCancellationRequested();
        onProgress(new ScanProgress(0, 0, "MEMORY"));

        // Inclui o próprio scanner para garantir um item verificável no teste,
        // mesmo quando o Windows bloqueia a leitura de outros processos.
        string? ownPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(ownPath) && File.Exists(ownPath))
        {
            var own = await Task.Run(() => FileAnalyzer.Analyze(ownPath, "SCANNER"), cancellationToken);
            AddUnique(own);
            completed++;
            onProgress(new ScanProgress(completed, 0, "FILES"));
        }

        var processes = await Task.Run(() => ProcessScanner.Scan(
            (done, total) => onProgress(new ScanProgress(completed + done, 0, "FILES")),
            cancellationToken,
            maxFiles: 4), cancellationToken);

        foreach (var item in processes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddUnique(item);
        }

        completed = report.Count;
        onProgress(new ScanProgress(completed, 0, "REPORT"));
        return report;

        void AddUnique(ScanResult item)
        {
            if (item.Sha256.Length == 64 && seenHashes.Add(item.Sha256))
                report.Add(item);
        }
    }
}