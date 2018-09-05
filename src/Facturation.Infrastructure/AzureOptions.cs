namespace Facturation.Infrastructure
{
    /// <summary>
    /// Regroupe la configuration Azure necessaire pour la solution facturation.
    /// </summary>
    public class AzureOptions
    {
        public string BlobStorageConnectionString { get; set; }
        public string BlobContainerName { get; set; }
        public string QueueStorageConnectionString { get; set; }
        public string QueueName { get; set; }
        public string ServiceBusNamespace { get; set; }
        public string ServiceBusTopic { get; set; }
        public string ServiceBusSubscription { get; set; }
        public string ServiceBusKeyName { get; set; }
        public string ServiceBusKey { get; set; }
        public string ServiceBusConnectionString { get; set; }
        public string EventGridTopicEndpoint { get; set; }
        public string EventGridTopicKey { get; set; }
        public string SearchServiceName { get; set; }
        public string SearchIndexName { get; set; }
        public string SearchApiVersion { get; set; } = "2017-11-11";
        public string SearchAdminApiKey { get; set; }
        public string RedisConnectionString { get; set; }
        public string KeyVaultUrl { get; set; }
        public string AadTenantId { get; set; }
        public string AadClientId { get; set; }
        public string AadClientSecret { get; set; }
        public bool UseManagedIdentity { get; set; }
        public string ManagedIdentityClientId { get; set; }
        public string ApplicationInsightsInstrumentationKey { get; set; }
        public string CosmosEndpoint { get; set; }
        public string CosmosKey { get; set; }
        public string CosmosDatabase { get; set; }
        public string CosmosCollection { get; set; }
    }
}
