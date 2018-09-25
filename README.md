# Facturation Azure (mise a jour 2018-09-25)

Modernisation de la solution `C:\GitHub\dotnet core` vers l'ecosysteme Azure disponible au 25 septembre 2018 : .NET Core 2.1, SDK Azure unifies, Event Grid, Cosmos DB audit, conteneurisation Docker/Helm et pipeline Azure DevOps (ex VSTS).

## Projets

- `src/Facturation.Domain` (`netstandard2.0`) : modeles metiers partages.
- `src/Facturation.Data` (`netstandard2.0`) : acces donnees EF Core 2.1 ciblant Azure SQL Database.
- `src/Facturation.Infrastructure` (`netstandard2.0`) : integrations Azure (Storage 9.x, Service Bus SDK, Event Grid, Azure Search SDK, Key Vault MSI, Cosmos audit, StackExchange.Redis 2.x).
- `src/Facturation.Api` (`netcoreapp2.1`) : API REST (Azure AD, Response Compression, Health Checks, Application Insights, audit Cosmos).
- `src/Facturation.Worker` (`netcoreapp2.1`) : worker `BackgroundService` (WebJob/ACI/AKS) consommant Storage Queue et republiait les evenements.

## Nouveautes DevOps / Conteneurs

- `deploy/docker/` : Dockerfiles multi-stage (API & Worker) + `docker-compose` pour tests locaux.
- `deploy/helm/facturation/` : chart Helm pour deploiement AKS (API/Worker, service, secrets externes).
- `azure-pipelines.yml` : pipeline Azure DevOps YAML (restore/build/test, artefacts, build/push images ACR, helm upgrade AKS).
- Azure DevOps (ex VSTS) : Repos Git, Boards (Kanban/Sprints), Pipelines CI/CD, Artifacts (NuGet/Docker).

## Prerequis

- .NET Core SDK 2.1.x (LTS 2018).
- Azure CLI 2.x et/ou PowerShell Az Module.
- Ressources Azure : SQL Database/MI, Storage (blob+queue), Service Bus, Event Grid Topic, Cosmos DB, Redis Cache, Key Vault, Application Insights, Azure Container Registry, cluster AKS.
- Azure DevOps : projet, service connections (ACR, AKS), feed Artifacts.

## Démarrage rapide (local)

1. Configurer `src/Facturation.Api/appsettings.json` et `src/Facturation.Worker/appsettings.json` ou variables d'environnement :
   - `Facturation:ConnectionString` ou `ConnectionStringSecretName` (Key Vault).
   - Section `Azure` (connexion Storage/Queue, Service Bus, Event Grid, Cosmos, Redis, Key Vault, instrumentation).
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
4. Lancer le worker :
   ```bash
   dotnet run --project src/Facturation.Worker/Facturation.Worker.csproj
   ```
5. Alternative conteneurs :
   ```bash
   docker-compose -f deploy/docker/docker-compose.yml up --build
   ```
   (Fournir les secrets via `.env` ou variables shell.)

## Pipeline Azure DevOps (CI/CD)

1. Importer le repo dans Azure DevOps Repos, creer Boards (Epic/Feature/User stories) et feed Artifacts.
2. Ajouter les service connections :
   - `AzureCR` (ACR) pour push images.
   - `AKS-Service-Connection` pour le cluster AKS.
3. Definir les variables `ACR_NAME`, secrets Event Grid / Cosmos / Storage dans Library (Variables/Variable Groups ou KeyVault-linked).
4. Creer un pipeline YAML en pointant vers `azure-pipelines.yml` :
   - **Build** : restore/build/test + publish artefacts (`drop`).
   - **Containerize** : build & push images `facturation/api` et `facturation/worker` sur ACR.
   - **Deploy** : `helm upgrade --install` du chart `deploy/helm/facturation` sur AKS.
5. Surveiller Application Insights + Azure Monitor (alertes) après deploiement.

## Documentation

- Architecture detaillee : `docs/architecture.md`.
- Historique : `history.fr.md`, `history.en.md`, `history.ar.md`.
- Portfolio mis a jour (README + history) dans `C:\GitHub\portfolio`.

## Contribution

- Respecter l'encodage ASCII (hors contenu multilingue ponctuel).
- Ajouter des tests automatises (xUnit 2.4) pour les evolutions majeures.
- Mettre a jour les pipelines et la doc (README, history, portfolio) en cas de nouvelle integration Azure/DevOps.
