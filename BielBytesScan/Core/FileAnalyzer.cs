using System.Security.Cryptography;
using System.Text;
namespace BielBytesScan.Core;
public static class FileAnalyzer
{
    private const int HeadLimit = 2 * 1024 * 1024;
    private static readonly string[] Markers = {
        "WriteProcessMemory","CreateRemoteThread","VirtualAllocEx","NtUnmapViewOfSection",
        "SetWindowsHookEx","GetAsyncKeyState","URLDownloadToFile","IsDebuggerPresent",
        "CheckRemoteDebuggerPresent","powershell -enc","mimikatz","keylogger",
        "vssadmin delete shadows","DisableAntiSpyware"
    };
    private static readonly string[] Packers = { "upx0","upx1",".themida",".vmp0",".vmp1",".aspack",".nsp0",".enigma1",".mpress1" };

    public static ScanResult Analyze(string path, string? kind = null)
    {
        var fi = new FileInfo(path);
        var r = new ScanResult { Path = path, Name = fi.Name, Kind = kind ?? (fi.Extension.Equals(".dll", StringComparison.OrdinalIgnoreCase) ? "DLL" : "ARQUIVO") };
        try
        {
            r.Size = fi.Length;
            byte[] head;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                var counts = new long[256];
                var buffer = new byte[1024 * 1024];
                head = new byte[Math.Min(stream.Length, HeadLimit)];
                int headCount = 0, read;
                long total = 0;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    sha.AppendData(buffer, 0, read);
                    for (int i = 0; i < read; i++) counts[buffer[i]]++;
                    if (headCount < head.Length) { int n = Math.Min(read, head.Length - headCount); Buffer.BlockCopy(buffer, 0, head, headCount, n); headCount += n; }
                    total += read;
                }
                r.Sha256 = Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
                if (total > 0)
                    foreach (long count in counts) if (count > 0) { double p = (double)count / total; r.Entropy -= p * Math.Log2(p); }
            }

            var text = Encoding.Latin1.GetString(head);
            foreach (var marker in Markers)
                if (text.Contains(marker, StringComparison.OrdinalIgnoreCase))
                    r.Indicators.Add(new Indicator("Indicador estático: " + marker, marker.Contains("mimikatz", StringComparison.OrdinalIgnoreCase) ? 18 : 7));

            r.IsPe = head.Length >= 2 && head[0] == (byte)'M' && head[1] == (byte)'Z';
            if (r.IsPe)
            {
                r.HasSignature = HasAuthenticodeDirectory(path);
                foreach (var packer in Packers)
                    if (text.Contains(packer, StringComparison.OrdinalIgnoreCase))
                        r.Indicators.Add(new Indicator("Seção/assinatura associada a packer: " + packer, 10));
                if (!r.HasSignature) r.Indicators.Add(new Indicator("Sem assinatura Authenticode detectada (não é prova de malware)", 2));
            }
            else r.Indicators.Add(new Indicator("Extensão executável sem cabeçalho MZ/PE reconhecido", 8));

            if (r.Entropy >= 7.5) r.Indicators.Add(new Indicator($"Entropia alta ({r.Entropy:F2})", 8));
            string lower = path.ToLowerInvariant();
            if (lower.Contains("\\appdata\\local\\temp\\") || lower.Contains("\\windows\\temp\\"))
                r.Indicators.Add(new Indicator("Executável localizado em pasta temporária", 5));
            if (lower.Contains("\\appdata\\roaming\\") || lower.Contains("\\downloads\\"))
                r.Indicators.Add(new Indicator("Executável em perfil do usuário", 2));
        }
        catch (Exception ex) { r.Error = ex.Message; r.Sha256 = ""; }
        return r;
    }

    private static bool HasAuthenticodeDirectory(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            using var br = new BinaryReader(fs);
            if (fs.Length < 0x40) return false;
            fs.Position = 0x3c;
            int pe = br.ReadInt32();
            if (pe < 0 || pe + 24 > fs.Length) return false;
            fs.Position = pe;
            if (br.ReadUInt32() != 0x4550) return false;
            fs.Position = pe + 20;
            ushort optionalSize = br.ReadUInt16();
            fs.Position = pe + 24;
            ushort magic = br.ReadUInt16();
            long directory = pe + 24 + (magic == 0x20b ? 112 : 96);
            long security = directory + 32;
            if (security + 8 > fs.Length || optionalSize < (magic == 0x20b ? 112 : 96) + 40) return false;
            fs.Position = security;
            return br.ReadUInt32() != 0 && br.ReadUInt32() != 0;
        }
        catch { return false; }
    }
}