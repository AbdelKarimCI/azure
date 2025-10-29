# Facturation Azure (mise a jour 2025-10-28)

Modernisation continue de l'exemple facture vers l'ecosysteme Azure. L'itération 2025 introduit Azure Functions isolees en .NET 8, les SDK Azure "Track 2" pour Storage et Service Bus, ainsi qu'une integration GitHub Actions avec tests d'integration automatises.

## Projets

- `src/Facturation.Domain` (`netstandard2.0`) : modeles metiers partages (clients, produits, factures).
- `src/Facturation.Data` (`netstandard2.0`) : acces donnees EF Core 2.1 pour Azure SQL, factory de repositories.
- `src/Facturation.Infrastructure` (`netstandard2.0`) : integrations Azure (Storage Track 2, Service Bus Track 2, Event Grid, Azure Search SDK 5.x, Key Vault, Cosmos audit, Redis).
- `src/Facturation.Api` (`netcoreapp2.1`) : API REST historique (Azure AD, Health Checks, Application Insights, audit Cosmos).
- `src/Facturation.Worker` (`net8.0`, Azure Functions v4 isole) : Function App Queue Trigger orchestrant recherche, audit Cosmos et diffusion Evenements.
- `tests/Facturation.Worker.IntegrationTests` (`net8.0`) : tests d'integration xUnit validant le traitement d'un message de facturation.

## Nouveautes 2025-11

- Migration du worker vers l'hebergement isole Azure Functions .NET 8 (`Program.cs`, `ConfigureFunctionsWorkerDefaults`), suppression de `FunctionsStartup`.
- Adoption des SDK Track 2 : `Azure.Storage.Blobs`, `Azure.Storage.Queues`, `Azure.Messaging.ServiceBus` avec initialisation idempotente (`IAzureInitializable`).
- Injection d'un `IFactureProvider` pour decoupler la fonction des repositories EF et faciliter les tests.
- Nouveau pipeline GitHub Actions (`.github/workflows/ci.yml`) ciblant .NET 8 : build du worker et execution des tests d'integration, publication des rapports TRX.

## Prerequis

- .NET SDK 8.0.x (SDK 9 autorise pour build, 8.0 cible runtime Functions).
- Azure Functions Core Tools v4 (>= 4.0.5542) pour `func start`.
- Azure CLI 2.x et/ou module PowerShell Az.
- Ressources Azure : SQL Database/MI, Storage (blob + queue), Service Bus, Event Grid Topic, Cosmos DB, Redis Cache, Key Vault, Application Insights, Azure Container Registry ou Function App.

## Demarrage rapide (local)

1. Configurer `src/Facturation.Api/appsettings.json` et `src/Facturation.Worker/appsettings.json` (section `Azure`) ou variables d'environnement :
   - `Facturation:ConnectionString` ou `ConnectionStringSecretName`.
   - `AzureWebJobsStorage`, `Azure:QueueName` (ou `FacturationQueueName`), secrets Service Bus / Event Grid / Cosmos.
2. Restaurer et compiler la solution :
   ```bash
   dotnet restore Facturation.Azure.sln
   dotnet build Facturation.Azure.sln -c Release
   ```
3. Lancer l'API historique :
   ```bash
   dotnet run --project src/Facturation.Api/Facturation.Api.csproj
   ```
4. Lancer les Azure Functions isolees :
   ```bash
   func start --script-root src/Facturation.Worker
   ```
   (Verifier `FUNCTIONS_WORKER_RUNTIME=dotnet-isolated` dans `local.settings.json`.)
5. Executer les tests d'integration :
   ```bash
   dotnet test tests/Facturation.Worker.IntegrationTests/Facturation.Worker.IntegrationTests.csproj
   ```

## Integration continue

- GitHub Actions (`.github/workflows/ci.yml`) : cache NuGet, build du worker en Release, tests d'integration xUnit, publication des rapports TRX.
- Pipeline Azure DevOps historique (`azure-pipelines.yml`) conserve la conteneurisation Docker/Helm pour les deploiements AKS / ACR (non mis a jour sur .NET 8).

## Documentation

- Architecture : `docs/architecture.md`.
- Historique : `history.fr.md`, `history.en.md`, `history.ar.md`.
- Portfolio : `C:\GitHub\portfolio` (README + history).

## Contribution

- Respecter l'encodage ASCII lorsque possible (contenu multilingue permis dans les historiques).
- Ajouter des tests automatises pour les evolutions metiers.
- Mettre a jour README, historique et portfolio lors de toute modification d'integration Azure ou CI/CD.
