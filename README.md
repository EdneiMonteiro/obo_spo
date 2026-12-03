# OBO Graph SharePoint Demo

[![ORCID](https://img.shields.io/badge/ORCID-0009--0006--0765--4201-A6CE39?logo=orcid&logoColor=white)](https://orcid.org/0009-0006-0765-4201)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0--LTS-512BD4?logo=dotnet&logoColor=white)](#)
[![Azure](https://img.shields.io/badge/Cloud-Azure-0078D4?logo=microsoftazure&logoColor=white)](#)
[![CI](https://github.com/EdneiMonteiro/obo_spo/actions/workflows/ci.yml/badge.svg)](https://github.com/EdneiMonteiro/obo_spo/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/EdneiMonteiro/obo_spo)](https://github.com/EdneiMonteiro/obo_spo/releases)
[![Last commit](https://img.shields.io/github/last-commit/EdneiMonteiro/obo_spo)](https://github.com/EdneiMonteiro/obo_spo/commits)

## Visão Geral

Este repositório contém código de referência e prova de conceito (PoC) para demonstrar a implementação do fluxo **On-Behalf-Of (OBO)** com **Microsoft Entra ID** e **Microsoft Graph** em **.NET 8**, listando documentos do **SharePoint Online** com as permissões delegadas do usuário autenticado.

## Arquitetura do Fluxo OBO

```mermaid
sequenceDiagram
    autonumber
    actor User as Usuário (Navegador)
    participant App as OboWebDemo (.NET 8)
    participant Entra as Microsoft Entra ID
    participant Graph as Microsoft Graph API
    participant SPO as SharePoint Online

    User->>App: Acessa /Documents
    App->>Entra: Autenticação OpenID Connect
    Entra-->>App: ID Token + Authorization Code
    App->>Entra: Aquisição de token delegado (OBO + Certificado)
    Entra-->>App: Access Token (Sites.Read.All, Files.Read.All)
    App->>Graph: GET /v1.0/sites/{host}:{path} + /drives + /children
    Graph->>SPO: Consulta respeitando ACLs do usuário autenticado
    SPO-->>Graph: Itens autorizados
    Graph-->>App: JSON (ordenado por lastModifiedDateTime)
    App-->>User: Renderiza lista de documentos e trilha de passos
```

Para aprofundamento arquitetural e passo a passo completo de configuração no Entra ID, consulte:

- [Arquitetura da PoC](docs/arquitetura-poc.md)
- [Tutorial de configuração](docs/tutorial-configuracao.md)
- [Histórico de mudanças (CHANGELOG)](CHANGELOG.md)
- [Política de segurança (SECURITY)](SECURITY.md)

## Aviso Importante

Este repositório contém **código de exemplo e não é destinado para uso em produção**.

Antes de utilizar qualquer parte deste projeto em um ambiente produtivo ou crítico, revise, valide, proteja e adapte o código conforme os requisitos da sua organização (segurança, escalabilidade, confiabilidade, observabilidade, custos e conformidade). Consulte [DISCLAIMER.md](./DISCLAIMER.md) e [SUPPORT.md](./SUPPORT.md).

## O que este exemplo demonstra

- Fluxo On-Behalf-Of (OBO) com Microsoft Entra ID para aquisição de token delegado
- Listagem de documentos do SharePoint via Microsoft Graph em nome do usuário autenticado
- Resolução automática de site, biblioteca ou subpasta a partir de uma URL do SharePoint (`OboSharePointService`)
- Autenticação confidencial com certificado (autoassinado em laboratório; Azure Key Vault ou Federated Identity Credentials recomendados para produção)

## Pré-requisitos

- .NET 8 SDK
- Uma App Registration no Microsoft Entra ID com permissões delegadas (`Sites.Read.All`, `Files.Read.All`)
- Um certificado (self-signed para lab ou emitido por CA para produção)
- Acesso a um site ou biblioteca do SharePoint Online

## Como iniciar

1. Clone este repositório.
2. Gere o certificado de demonstração:
   ```powershell
   .\scripts\New-OboDemoCertificate.ps1 -PfxPassword "ChangeThisPassword!"
   ```
3. Configure o `.env` na raiz do repositório (a partir de `.env.example`):
   - `AZURE_TENANT_ID`: GUID do tenant
   - `AZURE_CLIENT_ID`: Client ID da App Registration
   - `AZURE_CERTIFICATE_THUMBPRINT`: Thumbprint do certificado
   - `SHAREPOINT_URL`: URL do site, biblioteca ou pasta do SharePoint
4. Execute em ambiente não produtivo:
   ```powershell
   dotnet run --project .\src\OboWebDemo\OboWebDemo.csproj --launch-profile https
   ```
5. Acesse `https://localhost:7011` e valide o comportamento antes de qualquer adaptação.

## Testes automatizados

O projeto inclui testes unitários xUnit em `tests/OboWebDemo.Tests` validando a resolução de site/biblioteca/pasta, ordenação por data de modificação e tratamento de erros do Microsoft Graph:

```powershell
dotnet test OboDemo.sln
```

## Limites da demo

- OBO completo pressupõe que o access token do usuário chega a uma API middle-tier separada. Nesta demonstração o fluxo foi consolidado em uma única aplicação web confidencial.
- O fluxo usa permissão delegada: lista exclusivamente documentos que o usuário autenticado tem permissão para acessar.
- Se o tenant bloquear consentimento do usuário, o administrador precisa conceder consentimento para `Sites.Read.All` e `Files.Read.All`.
- O certificado local precisa conter chave privada; o upload no Entra ID usa apenas o `.cer` público.

## Suporte e Aviso Legal

Este projeto **não possui SLA nem suporte oficial** (veja [SUPPORT.md](./SUPPORT.md)) e está sujeito aos termos de [DISCLAIMER.md](./DISCLAIMER.md). Os nomes e serviços da Microsoft são utilizados apenas para fins descritivos, sem afiliação, endosso ou suporte oficial.

## 🤝 Contributing

Issue and pull request creation is restricted to collaborators. See [CONTRIBUTING.md](CONTRIBUTING.md) for details.
