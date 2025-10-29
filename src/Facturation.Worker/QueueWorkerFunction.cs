using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Facturation.Data;
using Facturation.Domain;
using Facturation.Infrastructure;
using Facturation.Infrastructure.Audit;
using Facturation.Infrastructure.Messaging;
using Facturation.Infrastructure.Search;
using Facturation.Infrastructure.Security;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Facturation.Worker
{
    public class QueueWorkerFunction
    {
        private static readonly SemaphoreSlim InitializationSemaphore = new SemaphoreSlim(1, 1);
        private static bool _resourcesInitialized;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly AzureOptions _options;
        private readonly ILogger<QueueWorkerFunction> _logger;
        private readonly IReadOnlyCollection<IAzureInitializable> _initializables;

        public QueueWorkerFunction(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            AzureOptions options,
            ILogger<QueueWorkerFunction> logger,
            IEnumerable<IAzureInitializable> initializables)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _initializables = (initializables ?? Array.Empty<IAzureInitializable>()).ToArray();
        }

        [Function("FacturationQueueProcessor")]
        public async Task RunAsync(
            [QueueTrigger("%FacturationQueueName%", Connection = "AzureWebJobsStorage")] string queueMessage,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(queueMessage))
            {
                _logger.LogWarning("Message de file vide recu. Aucun traitement effectue.");
                return;
            }

            if (string.IsNullOrEmpty(_options.QueueName))
            {
                _logger.LogWarning("Azure Queue Storage non configure. Le message est ignore.");
                return;
            }

            await EnsureAzureResourcesAsync(cancellationToken).ConfigureAwait(false);

            using (IServiceScope scope = _scopeFactory.CreateScope())
            {
                ConfigureRepositoryFactory(_configuration, scope.ServiceProvider);

                ISearchIndexer searchIndexer = scope.ServiceProvider.GetRequiredService<ISearchIndexer>();
                IEventPublisher eventPublisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
                IAuditWriter auditWriter = scope.ServiceProvider.GetRequiredService<IAuditWriter>();
                IFactureProvider factureProvider = scope.ServiceProvider.GetRequiredService<IFactureProvider>();

                try
                {
                    await ProcessMessageAsync(queueMessage, factureProvider, searchIndexer, eventPublisher, auditWriter).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur traitement message");
                }
            }
        }

        private async Task EnsureAzureResourcesAsync(CancellationToken cancellationToken)
        {
            if (_resourcesInitialized)
            {
                return;
            }

            await InitializationSemaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_resourcesInitialized)
                {
                    return;
                }

                foreach (IAzureInitializable initializable in _initializables)
                {
                    await initializable.InitializeAsync().ConfigureAwait(false);
                }

                _resourcesInitialized = true;
            }
            finally
            {
                InitializationSemaphore.Release();
            }
        }

        private static void ConfigureRepositoryFactory(IConfiguration configuration, IServiceProvider serviceProvider)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (serviceProvider == null)
            {
                throw new ArgumentNullException(nameof(serviceProvider));
            }

            var options = new FacturationOptions();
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

            if (string.IsNullOrEmpty(options.ConnectionString) &&
                !string.IsNullOrEmpty(options.ConnectionStringSecretName))
            {
                var secretProvider = serviceProvider.GetService<ISecretProvider>();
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

        private static async Task ProcessMessageAsync(
            string queueMessage,
            IFactureProvider factureProvider,
            ISearchIndexer searchIndexer,
            IEventPublisher eventPublisher,
            IAuditWriter auditWriter)
        {
            JObject content = ParseMessage(queueMessage);
            string type = content.Value<string>("type");

            switch (type)
            {
                case "facture-changed":
                case "recalculate-total":
                {
                    string numero = content.Value<string>("factureNumero");
                    Facture facture = await factureProvider.GetFactureAsync(numero).ConfigureAwait(false);
                    if (facture != null)
                    {
                        await searchIndexer.IndexFactureAsync(facture).ConfigureAwait(false);
                        var payload = new { facture.Numero, facture.TotalHT };
                        await eventPublisher.PublishAsync("InvoiceProcessed", JsonConvert.SerializeObject(payload)).ConfigureAwait(false);
                        await auditWriter.WriteAsync("factures-worker", new
                        {
                            type = "InvoiceProcessed",
                            factureNumero = facture.Numero,
                            facture.TotalHT
                        }).ConfigureAwait(false);
                    }
                    break;
                }
                case "facture-deleted":
                {
                    string numero = content.Value<string>("factureNumero");
                    await searchIndexer.DeleteFactureAsync(numero).ConfigureAwait(false);
                    await auditWriter.WriteAsync("factures-worker", new { type = "InvoiceRemovedFromSearch", factureNumero = numero }).ConfigureAwait(false);
                    break;
                }
                case "invoice-attachment-uploaded":
                {
                    await auditWriter.WriteAsync("factures-worker", new
                    {
                        type = "AttachmentUploaded",
                        factureNumero = content.Value<string>("factureNumero"),
                        fichier = content.Value<string>("FileName")
                    }).ConfigureAwait(false);
                    break;
                }
                default:
                {
                    await auditWriter.WriteAsync("factures-worker", new { type = "UnknownMessage", payload = content }).ConfigureAwait(false);
                    break;
                }
            }
        }

        private static JObject ParseMessage(string queueMessage)
        {
            try
            {
                return JObject.Parse(queueMessage);
            }
            catch (JsonReaderException)
            {
                string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(queueMessage));
                return JObject.Parse(decoded);
            }
            catch (FormatException ex)
            {
                throw new InvalidOperationException("Message de file invalide : impossible de l'interpreter comme JSON.", ex);
            }
        }
    }
}
