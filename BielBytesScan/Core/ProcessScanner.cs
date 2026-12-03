using System.Diagnostics;

namespace BielBytesScan.Core;

public static class ProcessScanner
{
    public static List<ScanResult> Scan(Action<int, int>? progress, CancellationToken ct)
    {
        var output = new List<ScanResult>();
        var processes = Process.GetProcesses().OrderBy(p => p.ProcessName).ToArray();
        int total = processes.Length;
        int index = 0;

        foreach (var process in processes)
        {
            index++;
            if (ct.IsCancellationRequested) break;
            try
            {
                if (process.Id == Environment.ProcessId || process.Id <= 4) continue;
                string? path = null;
                try { path = process.MainModule?.FileName; } catch { }

                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    output.Add(new ScanResult
                    {
                        Name = process.ProcessName,
                        Kind = "PROCESSO",
                        Path = "ACESSO RESTRITO",
                        Pid = process.Id,
                        Sha256 = "",
                        Error = "O Windows não permitiu ler o caminho deste processo."
                    });
                    continue;
                }

                var item = FileAnalyzer.Analyze(path, "PROCESSO");
                item.Pid = process.Id;
                output.Add(item);
            }
            catch { }
            finally
            {
                process.Dispose();
                if (index % 5 == 0 || index == total) progress?.Invoke(index, total);
            }
        }

        return output;
    }
}