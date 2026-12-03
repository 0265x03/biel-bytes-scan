# Biel Bytes - Scan

Scanner automático de segurança e auditoria para Windows 10/11 x64.

## Como funciona
- Ao abrir o aplicativo, inicia a verificação automaticamente, sem pedir seleção de pastas.
- Enumera unidades locais fixas e procura EXE, DLL, SYS, SCR e OCX.
- Inspeciona processos em execução quando o Windows permite acessar o executável.
- Calcula SHA-256, entropia e indicadores estáticos básicos.
- Consulta a API existente em `https://bielscanbytes.discloud.dev/scan`, mantendo o contrato anterior: `sha256`, `name`, `size` e `source`.
- Exibe progresso, resultados e exportação CSV.

## Observações
A varredura não desativa proteções do Windows nem tenta contornar permissões. Arquivos bloqueados ou protegidos podem ser ignorados ou registrados sem hash. Os indicadores são heurísticos: não confirmam malware. O cliente envia metadados e hashes, nunca o conteúdo dos arquivos.

## Build
O GitHub Actions publica um executável Windows x64 autocontido em **Actions → último workflow → Artifacts → BielBytesScan-Windows-x64**.
