namespace BielBytesScan.Core;

/// <summary>
/// Progresso agregado da operação. Não contém caminhos, nomes de arquivos ou
/// detalhes dos itens analisados, portanto pode ser usado pela interface sem
/// revelar dados da verificação.
/// </summary>
public sealed record ScanProgress(long Files, int Drives, string Stage);
