using System.Diagnostics;
using System.Security.Cryptography;

namespace BielBytesScan.Core;

public static class SystemScanner
{
    private static readonly string[] Extensions =
    {
        ".exe", ".dll", ".sys", ".scr", ".com", ".bat", ".cmd",
        ".ps1", ".vbs", ".js", ".jse", ".hta", ".msi", ".lnk"
    };

    public static Task<List<ScanResult>> RunAsync(Action<ScanProgress> onProgress, CancellationToken cancellationToken)
        => Task.Run(() => Run(onProgress, cancellationToken), cancellationToken);

    private static List<ScanResult> Run(Action<ScanProgress> onProgress, CancellationToken ct)
    {
        var results = new List<ScanResult>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<string>
        {
            Path.GetTempPath(),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "Windows", "Recent"),
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) is string profile ? Path.Combine(profile, "Downloads") : "",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "Windows", "Start Menu", "Programs", "Startup"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows", "Start Menu", "Programs", "Startup")
        };

        int driveCount = 0;
        foreach (var root in roots.Where(p => !string.IsNullOrWhiteSpace(p) && Directory.Exists(p)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            var pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                var dir = pending.Pop();
                IEnumerable<string> files = Array.Empty<string>();
                try { files = Directory.EnumerateFiles(dir); } catch { }
                foreach (var file in files)
                {
                    ct.ThrowIfCancellationRequested();
                    if (!seen.Add(file)) continue;
                    try
                    {
                        var info = new FileInfo(file);
                        if (!info.Exists) continue;
                        string ext = info.Extension.ToLowerInvariant();
                        if (!Extensions.Contains(ext) && !root.Contains("Temp", StringComparison.OrdinalIgnoreCase) &&
                            !root.Contains("Prefetch", StringComparison.OrdinalIgnoreCase) &&
                            !root.Contains("Recent", StringComparison.OrdinalIgnoreCase)) continue;
                        string hash;
                        using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                            hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
                        var item = new ScanResult
                        {
                            Name = info.Name, Path = info.FullName, Kind = ext.TrimStart('.').ToUpperInvariant(),
                            Size = info.Length, Sha256 = hash,
                            ApiStatus = "PENDENTE"
                        };
                        if (IsReviewLocation(file, ext))
                            item.Indicators.Add(new Indicator("Executável ou script em local que merece revisão", 20));
                        results.Add(item);
                    }
                    catch (Exception ex)
                    {
                        results.Add(new ScanResult { Name = Path.GetFileName(file), Path = file, Kind = "ACCESS_ERROR", ApiStatus = "ERRO", Error = ex.GetType().Name });
                    }
                }
                try
                {
                    foreach (var child in Directory.EnumerateDirectories(dir))
                    {
                        try
                        {
                            var attr = File.GetAttributes(child);
                            if ((attr & FileAttributes.ReparsePoint) == 0) pending.Push(child);
                        }
                        catch { }
                    }
                }
                catch { }
                if (results.Count % 25 == 0) onProgress(new ScanProgress(results.Count, driveCount, "FILES"));
            }
        }

        // Processos em execução e módulos acessíveis.
        foreach (var process in Process.GetProcesses())
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                string? path = null;
                try { path = process.MainModule?.FileName; } catch { }
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path) && seen.Add(path))
                {
                    try
                    {
                        var info = new FileInfo(path);
                        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
                        results.Add(new ScanResult { Name = info.Name, Path = info.FullName, Kind = "PROCESS", Size = info.Length, Sha256 = hash, Pid = process.Id });
                    }
                    catch { }
                }
                try
                {
                    foreach (ProcessModule module in process.Modules)
                    {
                        ct.ThrowIfCancellationRequested();
                        string modulePath = module.FileName;
                        if (!File.Exists(modulePath) || !seen.Add(modulePath)) continue;
                        try
                        {
                            var info = new FileInfo(modulePath);
                            using var stream = new FileStream(modulePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                            var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
                            results.Add(new ScanResult { Name = info.Name, Path = info.FullName, Kind = "DLL_MODULE", Size = info.Length, Sha256 = hash, Pid = process.Id });
                        }
                        catch { }
                    }
                }
                catch { }
            }
            finally { process.Dispose(); }
        }
        onProgress(new ScanProgress(results.Count, driveCount, "REPORT"));
        return results;
    }

    private static bool IsReviewLocation(string path, string extension)
    {
        if (!Extensions.Contains(extension)) return false;
        string p = path.ToLowerInvariant();
        return p.Contains("\\appdata\\local\\temp\\") ||
               p.Contains("\\windows\\temp\\") ||
               p.Contains("\\downloads\\") ||
               p.Contains("\\appdata\\roaming\\");
    }
}