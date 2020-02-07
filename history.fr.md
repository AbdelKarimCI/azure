# Historique du depot

Ce document resume les livrables principaux de la solution `azure` pour faciliter le suivi des migrations.

## 2020-02-06 | HEAD

### Azure Functions 3.0 (.NET Core 3.1) et alignement DevOps
- Conversion du worker `BackgroundService` en Function App Azure Functions v3 (queue trigger) conservant la logique metier (Azure Search, Cosmos audit, Service Bus / Event Grid) et ajout du support configuration via DI.
- Ajout des artefacts Functions (`host.json`, `local.settings.json`), fallback des options vers `AzureWebJobsStorage` / `FacturationQueueName` et initialisation unique des ressources Azure (`IAzureInitializable`).
- Mise a jour des conteneurs, du chart Helm et du pipeline Azure DevOps (.NET Core SDK 3.1.101, publication package Functions, image `mcr.microsoft.com/azure-functions/dotnet:3.0`).

## 2018-09-25 | 7c86c62

### Intégration Azure DevOps, AKS et conteneurs
- Ajout des Dockerfiles multi-stage (`deploy/docker`) et du chart Helm (`deploy/helm/facturation`) pour les déploiements sur Azure Kubernetes Service (AKS).
- Pipeline Azure DevOps YAML (`azure-pipelines.yml`) couvrant restore/build/test, publication d'artefacts, build/push images Azure Container Registry et `helm upgrade`.
- Documentation mise à jour (README, architecture) pour couvrir Azure DevOps (Repos, Boards, Pipelines, Artifacts), CI/CD, conteneurisation et gouvernance.

## 2018-09-04 | 4b1f23c

### Migration .NET Core 2.1 & services Azure 2018
- Passage des projets vers `netcoreapp2.1` / `netstandard2.0` (API, Worker, Domain, Data, Infrastructure) avec mises a jour EF Core 2.1.
- Adoption des SDK Azure recents : `Microsoft.Azure.ServiceBus`, Event Grid, Azure Search SDK 5.x, Key Vault avec Managed Identity, storage 9.x, StackExchange.Redis 2.x.
- Ajout d'un audit optionnel dans Cosmos DB (`CosmosAuditWriter`) et d'un `CompositeEventPublisher` (Service Bus + Event Grid).
- API ASP.NET Core 2.1 avec health checks, response compression, Application Insights, authentification Azure AD et journaux Cosmos.
- Worker converti en `BackgroundService` .NET Generic Host consommant Azure Storage Queue avec DI scoped.

## 2016-12-01 | 1e49d0a

### Premiere version ASP.NET Core 1.1
- Creation de la solution multi-projets (Domain, Data EF Core 1.1, Infrastructure, Web API, Worker console).
- Exposition des CRUD facturation (clients, produits, factures, details) via ASP.NET Core 1.1 + Storage Queue/WebJobs.
- Configuration des ressources Azure via `appsettings.json` (SQL, Storage, Service Bus) et injection de repositories EF.
