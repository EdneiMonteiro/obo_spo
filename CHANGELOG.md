# Changelog

Todas as mudanças relevantes deste projeto são registradas neste arquivo.

O formato segue [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/) e o
versionamento segue [Versionamento Semântico](https://semver.org/lang/pt-BR/).

## [1.0.0] - 2026-12-03

### Adicionado
- Aplicação web de referência em **.NET 8** (`OboWebDemo`) demonstrando autenticação OpenID Connect e fluxo **On-Behalf-Of (OBO)** via `Microsoft.Identity.Web` para consultar documentos do SharePoint Online usando Microsoft Graph.
- Resolução automática de site, biblioteca de documentos e subpasta a partir de uma URL do SharePoint (`OboSharePointService`).
- Script PowerShell `scripts/New-OboDemoCertificate.ps1` para criação de certificado autoassinado de laboratório.
- Documentação arquitetural e tutorial passo a passo em `docs/arquitetura-poc.md`, `docs/tutorial-configuracao.md` e `docs/apresentacao-obo.html`.
- Suite de testes unitários xUnit (`tests/OboWebDemo.Tests`), workflow de CI no GitHub Actions (`.github/workflows/ci.yml`), diagrama de sequência Mermaid no README e política de segurança (`SECURITY.md`).
