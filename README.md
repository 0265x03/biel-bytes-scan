# Biel Bytes Scan

Scanner Windows x64 (.NET 8) com interface preta/vermelha inspirada na referência visual do projeto.

## Funcionamento
- A interface não exibe nomes de arquivos, caminhos, processos ou resultados parciais.
- A análise percorre locais de interesse e unidades fixas acessíveis, coleta metadados e SHA-256 de arquivos executáveis e relacionados, e tenta inventariar processos e módulos.
- Não apaga arquivos, não encerra processos e não coloca itens em quarentena.
- Alguns arquivos e processos protegidos podem negar acesso; a cobertura depende das permissões do Windows.
- A classificação heurística é triagem, não confirmação de malware.

## Integração API / Discord
O scanner envia um relatório agregado para `POST https://bielscanbytes.discloud.dev/api/reports` com Bearer `SCAN_API_KEY`.
A API precisa estar configurada com `SCAN_API_KEY` e `BOT_API_KEY`. O bot Discord separado consulta `/api/bot/pending`, publica o resumo no canal e confirma em `/api/bot/ack/:id`.

Antes de executar o scanner no Windows, configure a variável de ambiente com a mesma chave privada definida na API:
```powershell
[Environment]::SetEnvironmentVariable("SCAN_API_KEY", "SUA_CHAVE_PRIVADA", "User")
```
Feche e abra o scanner depois de definir a variável. Não coloque a chave no GitHub nem compartilhe em prints ou chats.

O bot hospedado na Discloud deve ter as variáveis `DISCORD_BOT_TOKEN`, `DISCORD_CHANNEL_ID`, `BOT_API_KEY` e `API_BASE_URL`. Use um token novo se o anterior já foi compartilhado.

## Compilação
GitHub Actions compila para Windows x64 com .NET 8 e publica o artefato `BielBytesScan-Windows-x64`.

## Interface
A imagem fornecida é uma referência visual, não um projeto/código Dear ImGui. A aparência foi recriada no controle gráfico do Windows Forms, sem adicionar dependência ImGui inexistente no repositório.


## Configuração obrigatória da chave da API no Windows

O executável não contém uma chave secreta embutida. Para autenticar o envio, crie um arquivo chamado `scan.config` na mesma pasta de `BielBytesScan.exe`, com uma única linha:

```ini
SCAN_API_KEY=SUA_MESMA_CHAVE_CONFIGURADA_NA_DIScloud
```

Não publique esse arquivo no GitHub nem o envie para outras pessoas. Alternativamente, configure a variável de ambiente de usuário `SCAN_API_KEY`.

Se o envio falhar, o motivo técnico fica salvo localmente em:
`%LOCALAPPDATA%\\BielBytesScan\\last-api-error.txt`

Erros HTTP 401/403 indicam chave ausente/incorreta ou incompatível com a API. Erros 5xx/rede são repetidos automaticamente até três tentativas.
