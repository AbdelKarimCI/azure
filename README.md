# Facturation Azure (mise a jour 2018)

Modernisation de la solution `C:\GitHub\dotnet core` vers l'ecosysteme Azure disponible au 4 septembre 2018 : .NET Core 2.1, SDK Azure unifies, Event Grid et Cosmos DB optionnel.

## Projets

- `src/Facturation.Domain` (`netstandard2.0`) : modeles metiers partages.
- `src/Facturation.Data` (`netstandard2.0`) : acces donnees EF Core 2.1 vers Azure SQL.
- `src/Facturation.Infrastructure` (`netstandard2.0`) : SDK Azure (Storage 9.x, Service Bus, Event Grid, Search, Key Vault MSI, Cosmos audit...).
- `src/Facturation.Api` (`netcoreapp2.1`) : API REST App Service (Azure AD, Response Compression, Health Checks, Application Insights).
- `src/Facturation.Worker` (`netcoreapp2.1`) : worker `BackgroundService` pour WebJob/Container consommant Storage Queue et republiait les evenements.

## Pre-requis

- .NET Core SDK 2.1.x (LTS 2018).
- Ressources Azure provisionnees (SQL, Storage, Service Bus, Event Grid, Cosmos, Redis, Key Vault, App Insights) ou variables d'environnement/Key Vault config.

## Demarrage rapide

1. Mettre a jour `src/Facturation.Api/appsettings.json` et `src/Facturation.Worker/appsettings.json` :
   - `Facturation:ConnectionString` (ou `ConnectionStringSecretName` + Key Vault).
- **azure**: منصة ASP.NET Core 2.1 مع تكامل Azure (Event Grid، Cosmos، Service Bus SDK، BackgroundService) [![Docs](https://img.shields.io/badge/docs-README-blue?style=flat-square)](https://github.com/AbdelKarimCI/azure#readme)
2. Restaurer et compiler :
   ```bash
   dotnet restore Facturation.Azure.sln
   dotnet build Facturation.Azure.sln
   ```
3. API locale :
   ```bash
   dotnet run --project src/Facturation.Api/Facturation.Api.csproj
   ```
   - Health check : `https://localhost:5001/health`
4. Worker local :
   ```bash
   dotnet run --project src/Facturation.Worker/Facturation.Worker.csproj
   ```
   (Le worker se mettra en attente si `Azure:QueueStorageConnectionString` est vide.)

## Aller plus loin

- Documentation detaillee : `docs/architecture.md` (services utilises, flux, deploiement 2018).
- Scripts/ARM a deposer dans `deploy/`.
- Historique (FR/EN/AR) : voir `histoy.*.md` (nouvelle section).

Contribution : merci de rester en ASCII et d'ajouter des tests automatises (xUnit 2.4) pour les evolutions majeures.




