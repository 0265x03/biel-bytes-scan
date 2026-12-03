# Biel Bytes - API Test

Esta versão é exclusivamente para validar a integração com a API do site.

## O que o executável faz
- Não percorre discos, pastas ou processos.
- Gera somente um registro sintético `BIEL_BYTES_API_TEST_<data-hora>.txt`.
- Calcula o SHA-256 de um marcador fictício.
- Envia um único POST para `https://bielscanbytes.discloud.dev/scan`.
- Só mostra `API TEST OK` depois de receber confirmação HTTP de sucesso.
- Em falhas, mostra `SCAN FAILED` e grava o diagnóstico em:
  `%LOCALAPPDATA%\BielBytesScan\last-api-test.txt`

## Como testar
1. Baixe o artefato `BielBytesScan-Windows-x64` em GitHub Actions.
2. Execute `BielBytesScan.exe`.
3. Se mostrar `API TEST OK`, procure no painel administrativo um registro com nome iniciado por `BIEL_BYTES_API_TEST_`.
4. Se mostrar `SCAN FAILED`, abra o Executar do Windows (Win+R), cole `%LOCALAPPDATA%\BielBytesScan` e envie o conteúdo de `last-api-test.txt` para diagnóstico.

Este modo não realiza uma verificação de segurança do computador.
