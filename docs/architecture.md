# Plateforme de facturation sur Azure (2018)

## Vision d'ensemble

La solution `Facturation.Azure` passe sur .NET Core 2.1 et adopte les services Azure stabilises au 4 septembre 2018. Elle orchestre :

- **Facturation.Api** : API ASP.NET Core 2.1 (App Service, authentification Azure AD, Application Insights, Health Checks, compression HTTP).
- **Facturation.Worker** : worker `BackgroundService` .NET Core 2.1 (WebJobs / Container / VM) traitant les files Storage Queue et propageant les calculs.
- **Facturation.Data** : couche EF Core 2.1 cible Azure SQL Database (ou Managed Instance).
- **Facturation.Domain** : modeles metiers partages (netstandard2.0).
- **Facturation.Infrastructure** : SDK Azure actualises (Storage 9.x, Service Bus .NET Standard, Event Grid, Search SDK, Key Vault MSI, Cosmos DB audit, Redis StackExchange, etc.).

## Services Azure utilises

| Domaine | Service Azure (2018) | Usage |
| --- | --- | --- |
| Calcul | Azure App Service | Hebergement de `Facturation.Api` (in-process hosting, Health Checks, AI).
| Calcul | WebJobs / Azure Container Instance | Execution continue du `Facturation.Worker` (.NET Core 2.1 BackgroundService).
| Base de donnees | Azure SQL Database / Managed Instance | Persistance relationnelle via EF Core 2.1.
| Stockage | Azure Blob Storage | Archivage des pieces jointes.
| Stockage | Azure Storage Queue | Orchestration differée et recalcul des totaux.
| Message | Azure Service Bus Topics | Publication d'evenements (`InvoiceCreated`, `InvoiceUpdated`, ...).
| Evenements | Azure Event Grid | Projection en temps reel des evenements vers d'autres workloads serverless.
| Recherche | Azure Search (2017-11-11) | Indexation full-text via SDK officiel.
| Audit | Azure Cosmos DB (SQL API) | Traque des evenements (CosmosAuditWriter) et historique JSON.
| Cache | Azure Redis Cache (StackExchange) | Cache distribue optionnel pour l'API (Response/Distributed cache).
| Securite | Azure Key Vault + Managed Service Identity | Recuperation de secrets (chaine SQL) sans secret dans le code.
| Observabilite | Azure Application Insights / Azure Monitor | Telemetrie, traces, health probes.

## Evolutions 2018

- Passage a **.NET Core 2.1 / EF Core 2.1 / netstandard2.0** pour beneficier de la compatibilite bibliotheque accrue.
- Adoption du **SDK officiel Service Bus** (`Microsoft.Azure.ServiceBus`) et d'**Event Grid** pour la diffusion multi-canal des evenements.
- **Audit Cosmos DB** optionnel (document `audit`) pour tracer tous les evenements (API + worker).
- Support des **Managed Identities** pour Key Vault (via `AzureServiceTokenProvider`).
- **Health Checks**, **HTTPS redirection**, **Response Compression** et **StackExchange.Redis** dans l'API.
- Worker converti en **Generic Host** (`BackgroundService`) avec logging structuré.
- Passage au **SDK Azure Search** (5.0.3) pour les indexations `mergeOrUpload`.

## Flux applicatif actualise

1. **API**
   - Persiste dans Azure SQL Database (ou InMemory pour tests).
   - Publie un evenement via Service Bus ET Event Grid (fan-out composite) + ecrit dans Cosmos (audit).
   - Indexe la facture dans Azure Search et pousse des messages de recalcul sur Storage Queue.
   - Les uploads Blob emettent un message `invoice-attachment-uploaded` + audit.
2. **Worker**
   - Consulte la file Storage Queue (SDK 9.x), recalcul les totaux, republie `InvoiceProcessed`, met a jour la recherche et journalise dans Cosmos.
   - S'exécute en continu via `BackgroundService` et tire parti de la DI (services scope).
3. **Audit**
   - Cosmos DB conserve un historique structuré (categorie + payload) pour analyses / compliance.
4. **Secrets & identite**
   - Par defaut, l'API/Worker peuvent utiliser Managed Identity (ou fallback client secret) pour Key Vault.

## Fichiers clefs

- `Facturation.Azure.sln` : solution multi-projets .NET Core 2.1.
- `src/Facturation.Api/Startup.cs` : configuration App Service, AI, AD, Redis, Health Checks, Event Grid/Service Bus, Cosmos.
- `src/Facturation.Api/Controllers/*` : orchestration fan-out + audit + nouveaux endpoints (attachments HTTPS).
- `src/Facturation.Infrastructure/*` : implementations actualisees (ServiceBusTopicPublisher SDK, EventGridPublisher, CosmosAuditWriter, AzureSearchIndexer SDK, AzureKeyVaultSecretProvider MSI...).
- `src/Facturation.Worker/QueueWorker.cs` : worker generique (HostedService) consommant Storage Queue + DI scopes.
- `docs/` : ce document + futurs scripts de provisioning (`deploy/`).

## Mise en service (2018)

1. Provisionner via ARM/Azure CLI : SQL DB/MI, Storage (blob+queue), Service Bus, Event Grid Topic, Cosmos DB, Redis, Key Vault (avec access policies), Application Insights.
2. Renseigner `appsettings.json` (API/Worker) : connection strings (ou secrets Key Vault) + toggles Event Grid/Cosmos.
3. Deployer l'API (`dotnet publish` + `az webapp deploy` ou pipeline DevOps). Activer Health Checks / Always On.
4. Deployer le worker (WebJob continu, Azure Container Instance ou AKS job) en fournissant `appsettings.json` et identite geree.
5. Initialiser l'index Azure Search (schema `factures`) et le conteneur Cosmos (throughput 400 RU preconfigure dans l'initialisation).
6. Valider la telemetrie (Application Insights) et les health checks (`/health`).

## Limitations & pistes

- Cosmos DB et Event Grid sont optionnels : si non configures, la DI bascule sur `NullAuditWriter` / `NoopEventPublisher`.
- La gestion des idempotences reste a elaborer pour les relectures Storage Queue (ajouter un store de deduplication si necessaire).
- Les procedures de rehydratation (index search / cosmos) pourraient etre scriptées (Azure Data Factory, Azure Functions).
- Tests unitaires/integration a renforcer (xUnit 2.4, testcontainers) ainsi que la securisation (AAD B2C, Conditional Access).
