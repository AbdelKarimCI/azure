using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Queue;

namespace Facturation.Infrastructure.Messaging
{
    /// <summary>
    /// Implementation basee sur Azure Queue Storage
    /// </summary>
    public class AzureQueueDispatcher : IQueueDispatcher, IAzureInitializable
    {
        private readonly CloudQueue _queue;

        public AzureQueueDispatcher(string connectionString, string queueName)
        {
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new ArgumentNullException(nameof(connectionString));
            }

            if (string.IsNullOrEmpty(queueName))
            {
                throw new ArgumentNullException(nameof(queueName));
            }

            CloudStorageAccount account = CloudStorageAccount.Parse(connectionString);
            CloudQueueClient client = account.CreateCloudQueueClient();
            _queue = client.GetQueueReference(queueName.ToLowerInvariant());
        }

        public Task InitializeAsync()
        {
            return _queue.CreateIfNotExistsAsync();
        }

        public Task EnqueueAsync(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                throw new ArgumentNullException(nameof(message));
            }

            CloudQueueMessage queueMessage = new CloudQueueMessage(Convert.ToBase64String(Encoding.UTF8.GetBytes(message)));
            return _queue.AddMessageAsync(queueMessage);
        }
    }
}
