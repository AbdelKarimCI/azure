# Repository History

This file highlights the key milestones for the `azure` solution.

## 2018-09-25 | HEAD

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
