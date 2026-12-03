using System.Diagnostics;
namespace BielBytesScan.Core;
public static class ProcessScanner
{
    public static List<ScanResult> Scan(Action<string>? status, CancellationToken ct)
    {
        var output = new List<ScanResult>();
        foreach (var process in Process.GetProcesses().OrderBy(p => p.ProcessName))
        {
            if (ct.IsCancellationRequested) break;
            try
            {
                if (process.Id == Environment.ProcessId || process.Id <= 4) continue;
                string? path = null;
                try { path = process.MainModule?.FileName; } catch { }
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    output.Add(new ScanResult { Name = process.ProcessName, Kind = "PROCESSO", Path = "ACESSO RESTRITO", Pid = process.Id, Sha256 = "", Error = "O Windows não permitiu ler o caminho deste processo." });
                    continue;
                }
                status?.Invoke($"Analisando processo {process.ProcessName} · PID {process.Id}");
                var file = FileAnalyzer.Analyze(path, "PROCESSO");
                file.Pid = process.Id;
                output.Add(file);
            }
            catch { }
            finally { process.Dispose(); }
        }
        return output;
    }
}