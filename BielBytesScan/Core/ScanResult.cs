namespace BielBytesScan.Core;
public enum Verdict { Limpo, Suspeito, AltoRisco }
public sealed record Indicator(string Text, int Weight);
public sealed class ScanResult
{
    public string Path { get; init; } = "";
    public string Name { get; init; } = "";
    public string Kind { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    public double Entropy { get; set; }
    public bool IsPe { get; set; }
    public bool HasSignature { get; set; }
    public int? Pid { get; set; }
    public string ApiStatus { get; set; } = "PENDENTE";
    public string? Error { get; set; }
    public List<Indicator> Indicators { get; } = new();
    public int Score => Math.Min(100, Indicators.Sum(x => x.Weight));
    public Verdict Verdict => Score >= 50 ? Verdict.AltoRisco : Score >= 20 ? Verdict.Suspeito : Verdict.Limpo;
    public string VerdictText => Verdict switch { Verdict.AltoRisco => "ALTO RISCO", Verdict.Suspeito => "SUSPEITO", _ => "LIMPO" };
}