using System;
using System.Threading.Tasks;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

namespace Facturation.Infrastructure.Messaging
{
    /// <summary>
    /// Implementation basee sur Azure Queue Storage
    /// </summary>
    public class AzureQueueDispatcher : IQueueDispatcher, IAzureInitializable
    {
        private readonly QueueClient _queue;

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

            _queue = new QueueClient(
                connectionString,
                queueName.ToLowerInvariant(),
                new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 });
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

            return _queue.SendMessageAsync(message);
        }
    }
}
