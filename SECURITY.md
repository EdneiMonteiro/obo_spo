# Política de Segurança

## Reportando uma vulnerabilidade

Este repositório é uma prova de conceito educacional. Caso encontre uma
vulnerabilidade de segurança ou exposição acidental de credenciais, não abra
uma issue pública.

Reporte o problema de forma privada usando **Report a vulnerability** na aba
**Security** deste repositório no GitHub (GitHub Private Vulnerability Reporting).

## Boas práticas de uso

- Nunca versione arquivos `.env`, certificados `.pfx`, senhas ou segredos de App Registration.
- Em ambientes produtivos, substitua certificados locais autoassinados por Azure Key Vault com rotação controlada ou Managed Identity / Federated Identity Credentials.
- Consulte [DISCLAIMER.md](DISCLAIMER.md) antes de qualquer adaptação para produção.
