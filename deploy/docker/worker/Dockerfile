# Stage 1: build
FROM mcr.microsoft.com/dotnet/sdk:3.1 AS build
WORKDIR /src
COPY ./src/Facturation.Domain/Facturation.Domain.csproj src/Facturation.Domain/
COPY ./src/Facturation.Data/Facturation.Data.csproj src/Facturation.Data/
COPY ./src/Facturation.Infrastructure/Facturation.Infrastructure.csproj src/Facturation.Infrastructure/
COPY ./src/Facturation.Worker/Facturation.Worker.csproj src/Facturation.Worker/
RUN dotnet restore src/Facturation.Worker/Facturation.Worker.csproj
COPY ./src/ ./src/
RUN dotnet publish src/Facturation.Worker/Facturation.Worker.csproj -c Release -o /tmp/publish

# Stage 2: runtime
FROM mcr.microsoft.com/azure-functions/dotnet:3.0
ENV AzureWebJobsScriptRoot=/home/site/wwwroot \
    AzureFunctionsJobHost__Logging__Console__IsEnabled=true
WORKDIR /home/site/wwwroot
COPY --from=build /tmp/publish .
