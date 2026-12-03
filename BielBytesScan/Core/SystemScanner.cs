namespace BielBytesScan.Core;

public sealed record ScanProgress(long Files, int Drives, string Stage);

/// <summary>Varredura automática das unidades fixas e dos processos acessíveis.</summary>
public static class SystemScanner
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
        { ".exe", ".dll", ".sys", ".scr", ".ocx" };

    public static async Task<List<ScanResult>> RunAsync(
        Action<ScanProgress> onProgress,
        CancellationToken cancellationToken)
    {
        var report = new List<ScanResult>();
        var seenHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long files = 0;
        int driveCount = 0;

        cancellationToken.ThrowIfCancellationRequested();
        onProgress(new ScanProgress(0, 0, "MEMORY"));
        var processes = await Task.Run(() => ProcessScanner.Scan(
            (done, total) =>
            {
                long processProgress = total <= 0 ? 5 : 2 + (long)(5.0 * done / total);
                onProgress(new ScanProgress(processProgress, 0, "MEMORY"));
            },
            cancellationToken), cancellationToken);
        foreach (var item in processes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddUnique(item);
        }

        var drives = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed).ToList();
        driveCount = drives.Count;
        onProgress(new ScanProgress(files, driveCount, "FILES"));

        foreach (var drive in drives)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!drive.IsReady) continue;

            foreach (string file in EnumerateExecutableFiles(drive.RootDirectory.FullName, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var item = await Task.Run(() => FileAnalyzer.Analyze(file), cancellationToken);
                files++;
                AddUnique(item);

                if (files % 8 == 0)
                    onProgress(new ScanProgress(files, driveCount, "FILES"));
            }
        }

        onProgress(new ScanProgress(files, driveCount, "REPORT"));
        return report;

        void AddUnique(ScanResult item)
        {
            if (item.Sha256.Length == 64 && !seenHashes.Add(item.Sha256)) return;
            report.Add(item);
        }
    }

    private static IEnumerable<string> EnumerateExecutableFiles(string root, CancellationToken ct)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            ReturnSpecialDirectories = false
        };
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            string current = pending.Pop();
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(current, "*", options).ToArray(); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { continue; }

            foreach (string file in files)
            {
                ct.ThrowIfCancellationRequested();
                if (Extensions.Contains(Path.GetExtension(file))) yield return file;
            }

            IEnumerable<string> dirs;
            try { dirs = Directory.EnumerateDirectories(current, "*", options).ToArray(); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { continue; }

            foreach (string dir in dirs)
            {
                try
                {
                    if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0)
                        pending.Push(dir);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { }
            }
        }
    }
}