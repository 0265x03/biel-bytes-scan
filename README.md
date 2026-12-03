# Biel Bytes - Scan

Versão de teste rápido para Windows 10/11 x64.

## Teste atual
- Ao abrir, começa automaticamente.
- Analisa o próprio executável e até quatro executáveis de processos que o Windows permite acessar.
- Não percorre o disco inteiro nesta versão de teste.
- Envia os hashes e metadados para `https://bielscanbytes.discloud.dev/scan`.
- Só mostra `SCAN COMPLETED` quando pelo menos um item é enviado e todos os envios terminam com resposta HTTP de sucesso.
- Se o servidor retornar erro ou a conexão falhar, mostra `SCAN FAILED`.

## Interface
- Janela padrão do Windows: arrastar pela barra de título, minimizar, maximizar/restaurar e fechar.
- Fundo preto, olhos vermelhos, barra de progresso e lupa.
- Não exibe nomes de arquivos, processos, caminhos ou resultados parciais.

## Limitações
Esta é uma varredura pequena de teste, não uma auditoria completa do computador. O acesso a alguns processos pode ser bloqueado pelo Windows. Os arquivos não são enviados ao servidor; somente hash SHA-256 e metadados.

## Download
Abra GitHub Actions e baixe o artefato `BielBytesScan-Windows-x64` da execução mais recente.
