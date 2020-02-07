using System;
using System.Collections.Generic;
using Facturation.Infrastructure.Audit;
using Facturation.Infrastructure.Messaging;
using Facturation.Infrastructure.Search;
using Facturation.Infrastructure.Security;
using Facturation.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Facturation.Infrastructure.DependencyInjection
{
    public static class AzureServiceCollectionExtensions
    {
        public static IServiceCollection AddAzureInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            var options = new AzureOptions();
            configuration.GetSection("Azure").Bind(options);

            if (string.IsNullOrEmpty(options.QueueStorageConnectionString))
            {
                string queueStorage = configuration["AzureQueueStorageConnectionString"];
                if (string.IsNullOrEmpty(queueStorage))
                {
                    queueStorage = configuration["AzureWebJobsStorage"];
                }

                if (!string.IsNullOrEmpty(queueStorage))
                {
                    options.QueueStorageConnectionString = queueStorage;
                }
            }

            if (string.IsNullOrEmpty(options.QueueName))
            {
                string queueName = configuration["AzureQueueName"];
                if (string.IsNullOrEmpty(queueName))
                {
                    queueName = configuration["Azure__QueueName"];
                }

                if (!string.IsNullOrEmpty(queueName))
                {
                    options.QueueName = queueName;
                }
            }

            if (string.IsNullOrEmpty(options.BlobStorageConnectionString) &&
                !string.IsNullOrEmpty(options.QueueStorageConnectionString))
            {
                options.BlobStorageConnectionString = options.QueueStorageConnectionString;
            }
            services.AddSingleton(options);

            if (!string.IsNullOrEmpty(options.BlobStorageConnectionString) &&
                !string.IsNullOrEmpty(options.BlobContainerName))
            {
                var storage = new AzureAttachmentStorage(options.BlobStorageConnectionString, options.BlobContainerName);
                services.AddSingleton(storage);
                services.AddSingleton<IAttachmentStorage>(storage);
                services.AddSingleton<IAzureInitializable>(storage);
            }
            else
            {
                services.AddSingleton<IAttachmentStorage, NullAttachmentStorage>();
            }

            if (!string.IsNullOrEmpty(options.QueueStorageConnectionString) &&
                !string.IsNullOrEmpty(options.QueueName))
            {
                var queueDispatcher = new AzureQueueDispatcher(options.QueueStorageConnectionString, options.QueueName);
                services.AddSingleton(queueDispatcher);
                services.AddSingleton<IQueueDispatcher>(queueDispatcher);
                services.AddSingleton<IAzureInitializable>(queueDispatcher);
            }
            else
            {
                services.AddSingleton<IQueueDispatcher, NullQueueDispatcher>();
            }

            services.AddSingleton<IEventPublisher>(_ =>
            {
                var transports = new List<IEventPublisher>();

                if (!string.IsNullOrEmpty(options.ServiceBusConnectionString) &&
                    !string.IsNullOrEmpty(options.ServiceBusTopic))
                {
                    transports.Add(new ServiceBusTopicPublisher(options.ServiceBusConnectionString, options.ServiceBusTopic));
                }
                else if (!string.IsNullOrEmpty(options.ServiceBusNamespace) &&
                         !string.IsNullOrEmpty(options.ServiceBusTopic) &&
                         !string.IsNullOrEmpty(options.ServiceBusKeyName) &&
                         !string.IsNullOrEmpty(options.ServiceBusKey))
                {
                    transports.Add(new ServiceBusTopicPublisher(
                        options.ServiceBusNamespace,
                        options.ServiceBusTopic,
                        options.ServiceBusKeyName,
                        options.ServiceBusKey));
                }

                if (!string.IsNullOrEmpty(options.EventGridTopicEndpoint) &&
                    !string.IsNullOrEmpty(options.EventGridTopicKey))
                {
                    transports.Add(new EventGridPublisher(options.EventGridTopicEndpoint, options.EventGridTopicKey));
                }

                if (transports.Count == 0)
                {
                    return new NoopEventPublisher();
                }

                if (transports.Count == 1)
                {
                    return transports[0];
                }

                return new CompositeEventPublisher(transports.ToArray());
            });

            if (!string.IsNullOrEmpty(options.SearchServiceName) &&
                !string.IsNullOrEmpty(options.SearchIndexName) &&
                !string.IsNullOrEmpty(options.SearchAdminApiKey))
            {
                services.AddSingleton<ISearchIndexer>(_ => new AzureSearchIndexer(
                    options.SearchServiceName,
                    options.SearchIndexName,
                    options.SearchAdminApiKey,
                    options.SearchApiVersion));
            }
            else
            {
                services.AddSingleton<ISearchIndexer, NoopSearchIndexer>();
            }

            if (!string.IsNullOrEmpty(options.CosmosEndpoint) &&
                !string.IsNullOrEmpty(options.CosmosKey) &&
                !string.IsNullOrEmpty(options.CosmosDatabase) &&
                !string.IsNullOrEmpty(options.CosmosCollection))
            {
                var auditWriter = new CosmosAuditWriter(
                    options.CosmosEndpoint,
                    options.CosmosKey,
                    options.CosmosDatabase,
                    options.CosmosCollection);
                services.AddSingleton<IAuditWriter>(auditWriter);
                services.AddSingleton<IAzureInitializable>(auditWriter);
            }
            else
            {
                services.AddSingleton<IAuditWriter, NullAuditWriter>();
            }

            if (!string.IsNullOrEmpty(options.KeyVaultUrl))
            {
                services.AddSingleton<ISecretProvider>(_ => new AzureKeyVaultSecretProvider(options));
            }
            else
            {
                services.AddSingleton<ISecretProvider, NullSecretProvider>();
            }

            return services;
        }
    }
}

