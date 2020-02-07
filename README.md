# Facturation Azure (mise a jour 2020-02-06)

Modernisation de la solution `C:\GitHub\dotnet core` vers l'ecosysteme Azure disponible au 6 fevrier 2020 : Azure Functions 3.0 (runtime .NET Core 3.1), SDK Azure 2019/2020, Event Grid, Cosmos DB audit, conteneurisation Docker/Helm et pipeline Azure DevOps.

## Projets

- `src/Facturation.Domain` (`netstandard2.0`) : modeles metiers partages.
- `src/Facturation.Data` (`netstandard2.0`) : acces donnees EF Core 2.1 ciblant Azure SQL Database.
- `src/Facturation.Infrastructure` (`netstandard2.0`) : integrations Azure (Storage 9.x, Service Bus SDK, Event Grid, Azure Search SDK, Key Vault MSI, Cosmos audit, StackExchange.Redis 2.x).
- `src/Facturation.Api` (`netcoreapp2.1`) : API REST (Azure AD, Response Compression, Health Checks, Application Insights, audit Cosmos).
- `src/Facturation.Worker` (`netcoreapp3.1`, Azure Functions v3) : Function App queue trigger traitant les notifications facturation via DI, Azure Storage et Event Grid / Service Bus.

## Nouveautes 2020-02

- Migration du worker vers Azure Functions 3.0 (GA) avec runtime .NET Core 3.1, initialisation Azure partagee (`IAzureInitializable`) et support DI/Options.
- Traitement Storage Queue via trigger `FacturationQueueProcessor` (decodage base64/JSON) et conservation de la logique metier existante (Cosmos audit, Azure Search, Service Bus / Event Grid).
- Fallback configuration automatique vers les conventions Functions (`AzureWebJobsStorage`, `FacturationQueueName`, `AzureQueueName`) pour simplifier le parametrage.
- Nouveaux artefacts locaux (`host.json`, `local.settings.json`) et support Azure Functions Core Tools v3 pour le debug local.

## Nouveautes DevOps / Conteneurs

- Dockerfile worker base sur `mcr.microsoft.com/azure-functions/dotnet:3.0` avec publication dans `/home/site/wwwroot`.
- `docker-compose` et chart Helm mis a jour pour exposer `FUNCTIONS_WORKER_RUNTIME`, `AzureWebJobsStorage`, `FacturationQueueName` et secrets Storage compatibles Functions.
- Pipeline Azure DevOps (`azure-pipelines.yml`) installe le SDK .NET Core 3.1.101, publie l'artefact Functions et construit l'image Functions.
- Toujours : Docker multi-stage, Helm (`deploy/helm/facturation`), publication ACR/AKS via pipeline YAML.

## Prerequis

- .NET Core SDK 3.1.101 (et compatibilite 2.1 pour l'API legacy).
- Azure Functions Core Tools v3 (>= 3.0.2009) pour `func start` en local.
- Azure CLI 2.x et/ou PowerShell Az Module.
- Ressources Azure : SQL Database/MI, Storage (blob+queue), Service Bus, Event Grid Topic, Cosmos DB, Redis Cache, Key Vault, Application Insights, Azure Container Registry, cluster AKS ou Function App (plan consomme/dedie ou container).
- Azure DevOps : projet, service connections (ACR, AKS ou Function App), feed Artifacts.

## Demarrage rapide (local)

1. Configurer `src/Facturation.Api/appsettings.json` et `src/Facturation.Worker/appsettings.json` (`Azure`) ou variables d'environnement :
   - `Facturation:ConnectionString` ou `ConnectionStringSecretName` (Key Vault).
   - `AzureWebJobsStorage`, `AzureQueueName` (ou `Azure:QueueName`), secrets Service Bus / Event Grid / Cosmos.
2. Restaurer et compiler :
   ```bash
   dotnet restore Facturation.Azure.sln
   dotnet build Facturation.Azure.sln -c Release
   ```
3. Lancer l'API :
   ```bash
   dotnet run --project src/Facturation.Api/Facturation.Api.csproj
   ```
   - Health check : `https://localhost:5001/health`
4. Lancer les Azure Functions :
   ```bash
   func start --script-root src/Facturation.Worker
   ```
   (Configurer `AzureWebJobsStorage` et `FacturationQueueName` via `local.settings.json` ou variables shell.)
5. Alternative conteneurs :
   ```bash
   docker-compose -f deploy/docker/docker-compose.yml up --build
   ```
   (Fournir les secrets via `.env` ou variables shell, y compris `AzureWebJobsStorage`/`FacturationQueueName`.)

## Pipeline Azure DevOps (CI/CD)

1. Importer le repo dans Azure DevOps Repos, creer Boards (Epic/Feature/User stories) et feed Artifacts.
2. Ajouter les service connections :
   - `AzureCR` (ACR) pour push images.
   - `AKS-Service-Connection` pour le cluster AKS ou connection Function App si deploiement ZIP/container.
3. Definir les variables `ACR_NAME`, secrets Event Grid / Cosmos / Storage (incluant `AzureWebJobsStorage`, `AzureQueueStorageConnectionString`, `FacturationQueueName`) dans Library (Variable Groups ou KeyVault-linked).
4. Creer un pipeline YAML en pointant vers `azure-pipelines.yml` :
   - **Build** : restore/build/test + publish artefacts (`drop`), generation du package Functions.
   - **Containerize** : build & push images `facturation/api` et `facturation/worker` (Functions) sur ACR.
   - **Deploy** : `helm upgrade --install` du chart `deploy/helm/facturation` sur AKS (adapter si Function App).
5. Surveiller Application Insights + Azure Monitor (alertes) apres deploiement.

## Documentation

- Architecture detaillee : `docs/architecture.md`.
- Historique : `history.fr.md`, `history.en.md`, `history.ar.md`.
- Portfolio mis a jour (README + history) dans `C:\GitHub\portfolio`.

## Contribution

- Respecter l'encodage ASCII (hors contenu multilingue ponctuel).
- Ajouter des tests automatisees (xUnit 2.4) pour les evolutions majeures.
- Mettre a jour pipelines et doc (README, history, portfolio) en cas de nouvelle integration Azure/DevOps.
