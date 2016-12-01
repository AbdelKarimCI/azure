namespace Facturation.Infrastructure
{
    /// <summary>
    /// Regroupe la configuration Azure nécessaire pour la solution facturation.
    /// </summary>
    public class AzureOptions
    {
        public string BlobStorageConnectionString { get; set; }
        public string BlobContainerName { get; set; }
        public string QueueStorageConnectionString { get; set; }
        public string QueueName { get; set; }
        public string ServiceBusNamespace { get; set; }
        public string ServiceBusTopic { get; set; }
        public string ServiceBusKeyName { get; set; }
        public string ServiceBusKey { get; set; }
        public string SearchServiceName { get; set; }
        public string SearchIndexName { get; set; }
        public string SearchApiVersion { get; set; } = "2016-09-01";
        public string SearchAdminApiKey { get; set; }
        public string RedisConnectionString { get; set; }
        public string KeyVaultUrl { get; set; }
        public string AadTenantId { get; set; }
        public string AadClientId { get; set; }
        public string AadClientSecret { get; set; }
        public string ApplicationInsightsInstrumentationKey { get; set; }
    }
}
