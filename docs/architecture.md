# Plateforme de facturation sur Azure (2018-09-25)

## Vision d'ensemble

La solution `Facturation.Azure` s'appuie sur .NET Core 2.1 et les services Azure stabilises au 25 septembre 2018, date a laquelle **Azure DevOps** succede a VSTS. L'architecture couvre :

- **Facturation.Api** : API ASP.NET Core 2.1 (App Service ou conteneur AKS), authentification Azure AD, Application Insights, Health Checks, compression HTTP.
- **Facturation.Worker** : worker `BackgroundService` .NET Core 2.1 (WebJob, Azure Container Instance ou AKS CronJob) traitant les messages Storage Queue et synchronisant l'ecosysteme.
- **Facturation.Data** : EF Core 2.1 cibler Azure SQL Database (ou Managed Instance) avec resiliences.
- **Facturation.Domain** : modeles metiers partageables (netstandard2.0).
- **Facturation.Infrastructure** : SDK Azure 2018 (Storage 9.x, Service Bus client, Event Grid, Azure Search SDK 5.x, Key Vault MSI, Cosmos DB audit, StackExchange.Redis 2.x).
- **DevOps** : Azure DevOps (Repos, Boards, Pipelines, Artifacts) pour gerer code, backlog, CI/CD et packages.

## Services Azure utilises

| Domaine | Service | Usage |
| --- | --- | --- |
| Calcul | Azure App Service / AKS | Hebergement de l'API (in-process, health checks) via Web App ou conteneur Helm sur AKS.
| Traitement | WebJobs / ACI / AKS | Execution continue du worker .NET Core 2.1 (background queue processing).
| Donnees | Azure SQL Database / Managed Instance | Persistance relationnelle EF Core 2.1 (transactions, resiliences).
| Stockage | Azure Blob Storage | Archivage des pieces jointes facture.
| Orchestration | Azure Storage Queue | File differée pour recalculs et synchronisations.
| Messagerie | Azure Service Bus Topics | Publication evenements `Invoice*` vers consommateurs internes/externes.
| Evenements | Azure Event Grid | Projection temps reel des evenements vers Functions/Logic Apps.
| Recherche | Azure Search (2017-11-11) | Indexation full-text via SDK officiel.
| Audit | Azure Cosmos DB (SQL API) | Journalisation et audit JSON (CosmosAuditWriter).
| Cache | Azure Redis Cache | Cache distribue (StackExchange.Redis) pour réponse API et sessions.
| Securite | Azure Key Vault + Managed Identity | Recuperation des secrets (chaine SQL, clés) sans stockage statique.
| Observabilite | Azure Application Insights / Monitor | Telemetrie, traces, alertes, availability tests.
| DevOps | Azure DevOps Pipelines / Repos / Boards / Artifacts | CI/CD YAML, backlog agile, gestion de packages NuGet/Docker.

## Nouveautes 2018-09-25

- Passage global a **.NET Core 2.1** et EF Core 2.1 (`netcoreapp2.1` / `netstandard2.0`).
- Adoption des SDK Azure modernes : `Microsoft.Azure.ServiceBus`, Event Grid client, Azure Search SDK, Key Vault via `AzureServiceTokenProvider` (MSI), Storage 9.x et StackExchange.Redis 2.x.
- **Audit Cosmos DB** optionnel pour tracer API et worker (classe `CosmosAuditWriter`).
- **CompositeEventPublisher** verifiant Service Bus + Event Grid fan-out.
- Ajout d'un outillage **Docker** (`deploy/docker`) et **Helm** (`deploy/helm/facturation`) pour conteneurisation et deploiement AKS.
- Pipeline **Azure DevOps YAML** (`azure-pipelines.yml`) gerant restore/build/test, publication artefacts, build/push images vers ACR et `helm upgrade` sur AKS.
- Documentation sur l'utilisation d'**Azure DevOps** : Repos pour le code, Boards (Kanban/Sprints), Pipelines (CI/CD multi-stage), Artifacts (packages NuGet/Docker).

## Flux applicatif

1. **API**
   - Persiste les donnees dans Azure SQL Database (ou base InMemory pour tests).
   - Publie les evenements facture sur Service Bus et Event Grid, journalise l'action dans Cosmos DB.
   - Indexe la facture dans Azure Search et envoie des commandes `facture-changed` sur Storage Queue.
   - Gère l'upload de pieces jointes sur Blob Storage avec message d'audit.

2. **Worker**
   - Consomme Storage Queue (SDK 9.x), recalcul les totaux, republie `InvoiceProcessed`, met a jour Azure Search et Cosmos DB.
   - S'exécute comme `BackgroundService` .NET Generic Host (DI scoped + logging console/Application Insights).

3. **Audit & Observabilite**
   - Cosmos DB conserve l'historique JSON (categorie, payload, horodatage).
   - Application Insights collecte traces, dependances, metrics (API + worker). Azure Monitor configure alertes/health.

4. **Identites & Secrets**
   - Azure Key Vault avec Managed Identity (ou fallback client secret) pour récupérer les connection strings (SQL, Storage, Service Bus, Cosmos, Event Grid).

5. **DevOps & CI/CD**
   - Code gere dans **Azure DevOps Repos (Git)**, backlog dans **Boards** (features/US/bugs).
   - Pipeline multi-stage (`azure-pipelines.yml`): `Build` (restore/build/test/publish drop) -> `Containerize` (build/push Docker via Docker task) -> `Deploy` (Helm upgrade sur AKS).
   - Artefacts (drop + chart) publies dans **Azure Artifacts**. Option de promotions release via stage Azure DevOps ou GitHub releases.

## Fichiers clefs

- `Facturation.Azure.sln` : solution .NET Core 2.1 multi-projets.
- `src/Facturation.Api/Startup.cs` : composition racine (Azure AD, AI, Redis, Health Checks, Event Grid/Service Bus, Cosmos audit).
- `src/Facturation.Worker/QueueWorker.cs` : service hebergé traitant Storage Queue.
- `src/Facturation.Infrastructure/*` : integrations (ServiceBusTopicPublisher SDK, EventGridPublisher, CosmosAuditWriter, AzureSearchIndexer, AzureKeyVaultSecretProvider MSI...).
- `deploy/docker/` : Dockerfiles multi-stage + `docker-compose` pour run local.
- `deploy/helm/facturation/` : chart Helm (Deployment API/Worker, Service, helper).
- `azure-pipelines.yml` : pipeline Azure DevOps YAML (CI/CD complet).
- `docs/` : documentation architecture + directives de deploiement.

## Mise en service

1. Provisionner via ARM/Bicep/Azure CLI : SQL DB/MI, Storage (blob+queue), Service Bus namespace/topic, Event Grid Topic, Cosmos DB, Redis Cache, Key Vault (policy MSI), Application Insights, Azure Container Registry et cluster AKS.
2. Stocker les secrets dans Key Vault ou Azure DevOps variable groups. Configurer Managed Identity pour l'API/Worker (Web App ou AKS pod identity) si disponible.
3. Cloner le repo dans **Azure DevOps Repos**, creer Boards (backlog, sprint), activer Artifacts pour heberger packages.
4. Importer `azure-pipelines.yml` dans Azure DevOps Pipelines, definir les connexions de service (ACR, AKS) et variables (`ACR_NAME`, secrets).
5. Executer le pipeline : build/tests -> artefacts -> images -> helm upgrade sur l'environnement (namespace `facturation`).
6. Pour tests locaux : `docker-compose -f deploy/docker/docker-compose.yml up --build` (necessite variables d'env). 
7. Initialiser l'index Azure Search (`factures`) et la collection Cosmos (`audit`) si non existants. Configurer alertes Application Insights / Azure Monitor.

## Limitations & pistes

- Cosmos DB et Event Grid restent optionnels : fallback `NullAuditWriter` / `NoopEventPublisher` si non configures.
- La deduplication Storage Queue n'est pas implemente ; envisager Azure Functions ou table de dedupe.
- Ajouter des tests d'integration (xUnit, testcontainers) et scans securite (CredScan, WhiteSource) dans le pipeline.
- Etudier l'ajout d'environnements multiples (Dev/Test/Prod) via Azure DevOps Environments + approvals.
