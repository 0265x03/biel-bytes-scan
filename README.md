# Biel Bytes - Scan

Scanner automático de auditoria para Windows 10/11 x64.

## Interface e privacidade
- Tela minimalista preta com olhos vermelhos.
- Durante a análise, a tela mostra somente os olhos, a mensagem **VERIFICANDO MEMÓRIA...**, a barra e a lupa animada.
- Nomes de arquivos, caminhos, processos, resultados parciais e logs não são exibidos.
- Ao concluir e receber confirmação da API, mostra somente **SCAN COMPLETED**.
- Se a análise ou o envio falhar, não apresenta uma confirmação falsa: mostra **SCAN FAILED**. Se cancelada, mostra **SCAN CANCELLED**.

## Funcionamento
- Inicia a análise automaticamente ao abrir o executável, sem pedir seleção de pastas.
- Percorre unidades fixas locais procurando EXE, DLL, SYS, SCR e OCX.
- Inspeciona processos em execução quando o Windows permite acessar seus executáveis.
- Calcula SHA-256 e indicadores estáticos heurísticos.
- Depois que a varredura local termina, envia os hashes/metadados à API existente em `https://bielscanbytes.discloud.dev/scan`.
- Preserva o contrato individual existente: `sha256`, `name`, `size`, `source`. Só mostra conclusão após respostas HTTP bem-sucedidas para todos os itens enviados.

## Limitações
A aplicação não desativa proteções do Windows nem contorna permissões. Alguns arquivos protegidos podem não ser acessíveis. Os indicadores são heurísticos e não confirmam malware. O conteúdo dos arquivos não é enviado; apenas hashes e metadados.

## Build
O GitHub Actions publica o executável autocontido em **Actions → último workflow → Artifacts → BielBytesScan-Windows-x64**.
