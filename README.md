# Biel Bytes - API Test

Build temporário para validar o recebimento de um relatório pelo site.

## O que esta versão faz
- Não percorre o computador.
- Não lê pastas, arquivos ou processos.
- Cria apenas um registro sintético identificado como `BIEL_BYTES_API_TEST_<data-hora>.txt`.
- Calcula o SHA-256 de um marcador de teste e envia um único POST para `https://bielscanbytes.discloud.dev/scan`.
- Mantém o formato de payload existente: `sha256`, `name`, `size`, `source`.
- Só mostra `API TEST OK` depois de receber HTTP 2xx e não detectar uma rejeição explícita na resposta.
- Em caso de erro, mostra `SCAN FAILED`.

## Como testar
1. Baixe o artefato `BielBytesScan-Windows-x64` em GitHub Actions.
2. Execute `BielBytesScan.exe`.
3. Aguarde a tela indicar `API TEST OK`.
4. Abra o painel administrativo do site e procure um registro com nome começando por `BIEL_BYTES_API_TEST_`.

Este modo é apenas para teste de integração e não realiza uma verificação de segurança do PC.
