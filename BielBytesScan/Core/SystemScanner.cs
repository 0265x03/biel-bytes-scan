using System.Threading.Channels;

namespace BielBytesScan.Core;

public sealed record ScanProgress(long Files, int Drives, string Message);

/// <summary>Varre automaticamente as unidades fixas locais, sem solicitar seleção de pastas.</summary>
public static class SystemScanner
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
        { ".exe", ".dll", ".sys", ".scr", ".ocx" };

    public static async Task RunAsync(
        Action<ScanResult> onResult,
        Action<ScanProgress> onProgress,
        Action<string, string> onApiResult,
        CancellationToken cancellationToken)
    {
        var queue = Channel.CreateBounded<ScanResult>(new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = true,
            SingleReader = false
        });
        var seenHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var workers = Enumerable.Range(0, 3).Select(_ => Task.Run(async () =>
        {
            await foreach (var result in queue.Reader.ReadAllAsync(cancellationToken))
            {
                string status = await ApiClient.LookupAsync(result, cancellationToken);
                onApiResult(result.Name, status);
            }
        }, cancellationToken)).ToArray();

        try
        {
            long files = 0;
            int driveCount = 0;
            onProgress(new ScanProgress(0, 0, "Verificando processos em execução..."));
            var processes = await Task.Run(() => ProcessScanner.Scan(
                msg => onProgress(new ScanProgress(files, driveCount, msg)), cancellationToken), cancellationToken);
            foreach (var process in processes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                onResult(process);
                if (process.Sha256.Length == 64 && seenHashes.Add(process.Sha256))
                    await queue.Writer.WriteAsync(process, cancellationToken);
            }

            var drives = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed).ToList();
            driveCount = drives.Count;
            onProgress(new ScanProgress(files, driveCount, "Localizando executáveis nas unidades locais..."));

            foreach (var drive in drives)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!drive.IsReady) continue;
                onProgress(new ScanProgress(files, driveCount, $"Analisando unidade {drive.Name}..."));
                foreach (var file in EnumerateExecutableFiles(drive.RootDirectory.FullName, cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    ScanResult result = FileAnalyzer.Analyze(file);
                    files++;
                    onResult(result);
                    if (result.Sha256.Length == 64 && seenHashes.Add(result.Sha256))
                        await queue.Writer.WriteAsync(result, cancellationToken);
                    if (files % 10 == 0)
                        onProgress(new ScanProgress(files, driveCount, $"Analisando {drive.Name}: {Path.GetFileName(file)}"));
                }
            }
            onProgress(new ScanProgress(files, driveCount, "Finalizando envio dos resultados para a API..."));
        }
        finally
        {
            queue.Writer.TryComplete();
            try { await Task.WhenAll(workers); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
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
                    var attr = File.GetAttributes(dir);
                    if ((attr & FileAttributes.ReparsePoint) == 0) pending.Push(dir);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { }
            }
        }
    }
}
