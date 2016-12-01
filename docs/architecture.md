# Plateforme de facturation sur Azure

## Vision d'ensemble

La solution `Facturation.Azure` modernise les composants .NET Core existants en les orchestrant autour des services manages Azure disponibles au 1er decembre 2016. Elle se compose de :

- **Facturation.Api** : API REST ASP.NET Core 1.1 hebergeable sur Azure App Service avec authentification Azure AD et telemetrie Application Insights.
- **Facturation.Worker** : worker console executable en WebJob/VM/Cloud Service traitant les messages de file Azure Storage Queue.
- **Facturation.Data** : couche d'acces aux donnees (Entity Framework Core 1.1) ciblant Azure SQL Database.
- **Facturation.Domain** : modeles metiers partages.
- **Facturation.Infrastructure** : integrations communes (Blob Storage, Queue Storage, Service Bus, Azure Search, Key Vault, Redis...).

## Services Azure utilises

| Domaine | Service Azure (2016) | Usage dans la solution |
| --- | --- | --- |
| Calcul | Azure App Service | Hebergement de l'API `Facturation.Api`.
| Calcul | Azure WebJobs / Cloud Services | Hebergement du worker `Facturation.Worker` charge des traitements differes.
| Base de donnees | Azure SQL Database | Persistance relationnelle via EF Core.
| Stockage | Azure Blob Storage | Archivage des pieces jointes (controleur d'upload / telechargement).
| Message | Azure Storage Queue | Orchestration d'arriere-plan (recalcul totals, synchronisation).
| Message | Azure Service Bus Topics | Publication d'evenements metier vers d'autres systemes.
| Recherche | Azure Search | Indexation des factures pour la recherche temps reel.
| Cache | Azure Redis Cache | Cache distribue optionnel pour l'API.
| Securite | Azure Key Vault | Stockage des secrets (chaine de connexion SQL) recupere a l'execution.
| Identite | Azure Active Directory | Authentification OpenID Connect sur l'API.
| Observabilite | Azure Application Insights | Telemetrie applicative (activee via Startup).

## Flux applicatif

1. **API** : lors de la creation / modification d'une facture, l'API :
   - Persiste les donnees dans Azure SQL Database.
   - Publie un evenement Service Bus (`InvoiceCreated`, `InvoiceUpdated`, ...).
   - Indexe la facture dans Azure Search.
   - Alimente la file Azure Queue pour declencher les traitements differes.
2. **Worker** : lit la file `facturation-tasks`, recalcule les totaux et synchronise l'index de recherche. Les messages de suppression declenchent la purge de l'index.
3. **Pieces jointes** : les fichiers sont stockes dans Blob Storage (conteneur `facturation-pieces`). Un message d'audit est place dans la file pour eventuels post-traitements (ex : generation PDF).
4. **Secrets** : si `Facturation:ConnectionString` est vide, le nom du secret Key Vault est utilise pour recuperer la chaine de connexion SQL avant d'initialiser Entity Framework.
5. **Authentification** : `Startup` configure Azure AD (OpenID Connect + cookies). En absence de configuration, l'API retombe sur l'authentification cookie simple afin de faciliter le developpement local.

## Fichiers cles

- `Facturation.Azure.sln` : solution Visual Studio/Dotnet regroupant tous les projets.
- `src/Facturation.Api/Startup.cs` : configuration des services Azure, authentification, caching Redis et dependances EF.
- `src/Facturation.Api/Controllers/FacturesController.cs` : integration Blob/Queue/Service Bus/Azure Search.
- `src/Facturation.Worker/Program.cs` : worker de traitement sur Azure Queue.
- `src/Facturation.Infrastructure` : implementations Azure partagees (`AzureAttachmentStorage`, `ServiceBusTopicPublisher`, `AzureSearchIndexer`, `AzureKeyVaultSecretProvider`, etc.).
- `deploy/` (a creer selon besoins) : accueillera des templates ARM ou scripts d'automatisation si necessaire.

## Mise en service

1. Creer/provisionner les ressources Azure (SQL Database, App Service, Storage Account, Service Bus Namespace, Azure Search Service, Redis Cache, Key Vault, Application Insights) via le portail ou des templates ARM.
2. Renseigner les sections `Facturation`, `Azure` et `AzureAd` des `appsettings.json` (API et Worker) ou via variables d'environnement.
3. Publier l'API sur Azure App Service (`dotnet publish` + `az webapp deploy`).
4. Deployer le worker sur un WebJob continu attache au meme plan App Service ou sur une VM/Cloud Service.
5. Activer Application Insights (cle d'instrumentation) et configurer le plan de surveillance/alerting.

## Limitations & evolutions

- Les SDK .NET Core 1.1 de 2016 pour Service Bus etant inexistants, l'implementation repose sur l'API REST (HMAC SAS).
- Azure Search necessite la creation prealable de l'index (`factures`) via l'API/Portail.
- Pour rester coherent avec decembre 2016, Azure Functions et Cosmos DB ne sont pas utilises (Cosmos n'etait pas encore GA).
- Des tests automatises peuvent etre ajoutes (xUnit 2.2) pour les couches Domain/Data.
