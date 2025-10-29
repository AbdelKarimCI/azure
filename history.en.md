# Repository History

This file highlights the key milestones for the `azure` solution.

## 2025-10-28 | HEAD

### Azure Functions .NET 8 (isolated) & Track 2 SDKs
- Migrated `Facturation.Worker` to Azure Functions v4 isolated worker (.NET 8) with a `Program.cs` host and removal of `FunctionsStartup`.
- Swapped legacy Azure SDKs for Track 2 equivalents (`Azure.Storage.Blobs`, `Azure.Storage.Queues`, `Azure.Messaging.ServiceBus`) while keeping the shared `IAzureInitializable` bootstrap.
- Introduced an `IFactureProvider` abstraction plus the `Facturation.Worker.IntegrationTests` project that exercises the end-to-end queue processing path (search, audit, events).
- Added a GitHub Actions workflow targeting .NET 8 to restore, build and run the integration tests (publishing TRX artifacts).

## 2020-02-06 | 03d9c6b

### Azure Functions 3.0 (.NET Core 3.1) upgrade
- Replaced the .NET Generic Host worker with an Azure Functions v3 queue trigger while preserving the business workflow (Azure Search indexing, Cosmos audit, Event Grid / Service Bus fan-out).
- Added Functions artefacts (`host.json`, `local.settings.json`) and configuration fallbacks to `AzureWebJobsStorage` / `FacturationQueueName`, including a shared `IAzureInitializable` bootstrap.
- Updated containers, Helm chart and Azure DevOps pipeline (installs .NET Core SDK 3.1.101, publishes the Functions package, builds the `mcr.microsoft.com/azure-functions/dotnet:3.0` image).

## 2018-09-25 | 7c86c62

### Azure DevOps, containers & AKS rollout
- Added multi-stage Dockerfiles (`deploy/docker`) and Helm chart (`deploy/helm/facturation`) for Azure Kubernetes Service deployments.
- Introduced Azure DevOps YAML pipeline (`azure-pipelines.yml`) covering restore/build/test, artifact publication, Docker build/push to ACR and Helm upgrade.
- Documentation refreshed (README, architecture) to describe Azure DevOps (Repos, Boards, Pipelines, Artifacts), CI/CD best practices and container governance.

## 2018-09-04 | 4b1f23c

### Upgrade to .NET Core 2.1 & 2018 Azure services
- Projects retargeted to `netcoreapp2.1` / `netstandard2.0` (API, Worker, Domain, Data, Infrastructure) with EF Core 2.1.
- Modern Azure SDK stack: `Microsoft.Azure.ServiceBus`, Event Grid publisher, Azure Search SDK 5.x, Key Vault managed identity, Storage 9.x, StackExchange.Redis 2.x.
- Optional Cosmos DB audit trail (`CosmosAuditWriter`) and `CompositeEventPublisher` combining Service Bus and Event Grid.
- ASP.NET Core 2.1 API with health checks, response compression, Application Insights, Azure AD auth, Cosmos audit logging.
- Worker rewritten as a `BackgroundService` using the .NET Generic Host, consuming Azure Storage Queue with scoped DI.

## 2016-12-01 | 1e49d0a

### Initial ASP.NET Core 1.1 release
- First multi-project solution (Domain, EF Core Data, Infrastructure, Web API, console Worker).
- CRUD endpoints for billing entities (clients, products, invoices, details) powered by ASP.NET Core 1.1 and Storage Queue/WebJobs.
- Azure resources configured via `appsettings.json` (SQL, Storage, Service Bus) with repository factory for EF Core 1.1.
