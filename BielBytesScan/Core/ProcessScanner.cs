using System.Diagnostics;

namespace BielBytesScan.Core;

public static class ProcessScanner
{
    // Modo de teste: limita a coleta a poucos executáveis acessíveis.
    public static List<ScanResult> Scan(Action<int, int>? progress, CancellationToken ct, int maxFiles = 4)
    {
        var output = new List<ScanResult>();
        Process[] processes;
        try { processes = Process.GetProcesses(); }
        catch { return output; }

        int completed = 0;
        int inspected = 0;
        try
        {
            foreach (var process in processes)
            {
                ct.ThrowIfCancellationRequested();
                if (inspected >= maxFiles) break;
                inspected++;

                try
                {
                    if (process.Id == Environment.ProcessId || process.Id <= 4)
                        continue;

                    string? path = null;
                    try { path = process.MainModule?.FileName; }
                    catch { /* processo protegido pelo Windows */ }

                    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                        continue;

                    var item = FileAnalyzer.Analyze(path, "PROCESSO");
                    if (item.Sha256.Length == 64)
                    {
                        item.Pid = process.Id;
                        output.Add(item);
                    }
                }
                catch { /* processo encerrou ou ficou inacessível durante a leitura */ }
                finally
                {
                    completed++;
                    progress?.Invoke(completed, maxFiles);
                }
            }
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }

        return output;
    }
}