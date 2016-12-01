using Facturation.Infrastructure;
using System;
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

            if (!string.IsNullOrEmpty(options.ServiceBusNamespace) &&
                !string.IsNullOrEmpty(options.ServiceBusTopic) &&
                !string.IsNullOrEmpty(options.ServiceBusKeyName) &&
                !string.IsNullOrEmpty(options.ServiceBusKey))
            {
                services.AddSingleton<IEventPublisher>(_ => new ServiceBusTopicPublisher(
                    options.ServiceBusNamespace,
                    options.ServiceBusTopic,
                    options.ServiceBusKeyName,
                    options.ServiceBusKey));
            }
            else
            {
                services.AddSingleton<IEventPublisher, NoopEventPublisher>();
            }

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

            if (!string.IsNullOrEmpty(options.KeyVaultUrl) &&
                !string.IsNullOrEmpty(options.AadTenantId) &&
                !string.IsNullOrEmpty(options.AadClientId) &&
                !string.IsNullOrEmpty(options.AadClientSecret))
            {
                services.AddSingleton<ISecretProvider>(_ => new AzureKeyVaultSecretProvider(
                    options.KeyVaultUrl,
                    options.AadTenantId,
                    options.AadClientId,
                    options.AadClientSecret));
            }
            else
            {
                services.AddSingleton<ISecretProvider, NullSecretProvider>();
            }

            return services;
        }
    }
}

