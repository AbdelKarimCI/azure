using System;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Facturation.Data;
using Facturation.Domain;
using Facturation.Infrastructure;
using Facturation.Infrastructure.DependencyInjection;
using Facturation.Infrastructure.Messaging;
using Facturation.Infrastructure.Search;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Queue;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Facturation.Worker
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            IConfiguration configuration = BuildConfiguration();
            IServiceCollection services = new ServiceCollection();
            services.AddSingleton(configuration);
            services.AddAzureInfrastructure(configuration);
            IServiceProvider serviceProvider = services.BuildServiceProvider();

            await InitializeAzureResourcesAsync(serviceProvider);
            ConfigureRepositoryFactory(configuration, serviceProvider);

            AzureOptions azureOptions = serviceProvider.GetService<AzureOptions>();
            if (azureOptions == null || string.IsNullOrEmpty(azureOptions.QueueStorageConnectionString) || string.IsNullOrEmpty(azureOptions.QueueName))
            {
                Console.WriteLine("Azure Queue Storage non configure. Fin du worker.");
                return;
            }

            CloudQueue queue = await InitializeQueueAsync(azureOptions);
            ISearchIndexer searchIndexer = serviceProvider.GetService<ISearchIndexer>();
            IEventPublisher eventPublisher = serviceProvider.GetService<IEventPublisher>();
            FactureRepository factureRepository = RepositoryFactory.CreateFactureRepository();

            Console.WriteLine("Facturation.Worker demarre (Ctrl+C pour quitter).");

            while (true)
            {
                CloudQueueMessage message = await queue.GetMessageAsync();
                if (message == null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5));
                    continue;
                }

                try
                {
                    await ProcessMessageAsync(message, factureRepository, searchIndexer, eventPublisher);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Erreur traitement message: " + ex.Message);
                }
                finally
                {
                    await queue.DeleteMessageAsync(message);
                }
            }
        }

        private static IConfiguration BuildConfiguration()
        {
            string environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? "Production";

            return new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .AddJsonFile(string.Format(CultureInfo.InvariantCulture, "appsettings.{0}.json", environmentName), optional: true, reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build();
        }

        private static void ConfigureRepositoryFactory(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            FacturationOptions options = new FacturationOptions();
            configuration.GetSection("Facturation").Bind(options);

            if (string.IsNullOrEmpty(options.Provider))
            {
                options.Provider = configuration["FACTURATION_PROVIDER"];
            }

            if (string.IsNullOrEmpty(options.Database))
            {
                options.Database = configuration["FACTURATION_DBNAME"];
            }

            if (string.IsNullOrEmpty(options.ConnectionString))
            {
                options.ConnectionString = configuration["FACTURATION_CONNECTIONSTRING"];
            }

            if (string.IsNullOrEmpty(options.ConnectionString) && !string.IsNullOrEmpty(options.ConnectionStringSecretName))
            {
                var secretProvider = serviceProvider.GetService<Infrastructure.Security.ISecretProvider>();
                if (secretProvider != null)
                {
                    options.ConnectionString = secretProvider.GetSecretAsync(options.ConnectionStringSecretName).GetAwaiter().GetResult();
                }
            }

            if (string.Equals(options.Provider, "InMemory", StringComparison.OrdinalIgnoreCase))
            {
                string databaseName = string.IsNullOrEmpty(options.Database) ? "Facturation" : options.Database;
                RepositoryFactory.ConfigureInMemory(databaseName);
                return;
            }

            if (string.IsNullOrEmpty(options.ConnectionString))
            {
                throw new InvalidOperationException("Configurer Facturation:ConnectionString ou Facturation:Provider=InMemory avant de lancer le worker.");
            }

            RepositoryFactory.Configure(options.ConnectionString);
        }

        private static async Task InitializeAzureResourcesAsync(IServiceProvider serviceProvider)
        {
            var initializables = serviceProvider.GetServices<IAzureInitializable>();
            foreach (IAzureInitializable initializable in initializables)
            {
                await initializable.InitializeAsync();
            }
        }

        private static async Task<CloudQueue> InitializeQueueAsync(AzureOptions options)
        {
            CloudStorageAccount account = CloudStorageAccount.Parse(options.QueueStorageConnectionString);
            CloudQueueClient client = account.CreateCloudQueueClient();
            CloudQueue queue = client.GetQueueReference(options.QueueName.ToLowerInvariant());
            await queue.CreateIfNotExistsAsync();
            return queue;
        }

        private static async Task ProcessMessageAsync(CloudQueueMessage message, FactureRepository repository, ISearchIndexer searchIndexer, IEventPublisher eventPublisher)
        {
            string json = Encoding.UTF8.GetString(Convert.FromBase64String(message.AsString));
            JObject content = JObject.Parse(json);
            string type = content.Value<string>("type");
            Console.WriteLine("Message recu: " + type + " -> " + json);

            switch (type)
            {
                case "facture-changed":
                case "recalculate-total":
                {
                    string numero = content.Value<string>("factureNumero");
                    Facture facture = repository.GetByNumero(numero);
                    if (facture != null)
                    {
                        await searchIndexer.IndexFactureAsync(facture);
                        await eventPublisher.PublishAsync("InvoiceProcessed", JsonConvert.SerializeObject(new { facture.Numero, facture.TotalHT }));
                    }
                    break;
                }
                case "facture-deleted":
                {
                    string numero = content.Value<string>("factureNumero");
                    await searchIndexer.DeleteFactureAsync(numero);
                    break;
                }
                case "invoice-attachment-uploaded":
                {
                    // Traiter des actions complementaires comme la generation PDF au besoin.
                    break;
                }
                default:
                {
                    Console.WriteLine("Type de message inconnu: " + type);
                    break;
                }
            }
        }
    }
}
