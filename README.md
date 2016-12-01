# Facturation Azure

Solution derivee du code `\dotnet core` pour exploiter les services Azure.

## Projets

- `src/Facturation.Domain` : modeles metiers.
- `src/Facturation.Data` : acces donnees EF Core (Azure SQL).
- `src/Facturation.Infrastructure` : integrations Azure (Storage, Service Bus, Search, Key Vault, Redis...).
- `src/Facturation.Api` : API ASP.NET Core 1.1 hebergeable sur Azure App Service.
- `src/Facturation.Worker` : worker console pour WebJob/VM traitant la file Azure Queue.

## Demarrage rapide

1. Mettre a jour `appsettings.json` (API + Worker) avec les ressources Azure.
2. Executer `dotnet restore` puis `dotnet build Facturation.Azure.sln`.
3. Pour l'API : `dotnet run --project src/Facturation.Api/Facturation.Api.csproj`.
4. Pour le worker : `dotnet run --project src/Facturation.Worker/Facturation.Worker.csproj`.

Voir `docs/architecture.md` pour le descriptif detaille et les considerations de deploiement.
