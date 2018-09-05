using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Azure.ServiceBus;

namespace Facturation.Infrastructure.Messaging
{
    /// <summary>
    /// Publication Service Bus via le SDK .NET Standard (>= 2018).
    /// </summary>
    public class ServiceBusTopicPublisher : IEventPublisher, IDisposable
    {
        private readonly TopicClient _topicClient;

        public ServiceBusTopicPublisher(string connectionString, string topicName)
        {
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new ArgumentNullException(nameof(connectionString));
            }

            if (string.IsNullOrEmpty(topicName))
            {
                throw new ArgumentNullException(nameof(topicName));
            }

            ServiceBusConnectionStringBuilder builder = new ServiceBusConnectionStringBuilder(connectionString)
            {
                EntityPath = topicName
            };

            _topicClient = new TopicClient(builder, RetryPolicy.Default);
        }

        public ServiceBusTopicPublisher(string serviceBusNamespace, string topicName, string keyName, string key)
            : this(BuildConnectionString(serviceBusNamespace, keyName, key), topicName)
        {
        }

        public async Task PublishAsync(string subject, string payload)
        {
            if (string.IsNullOrEmpty(payload))
            {
                throw new ArgumentNullException(nameof(payload));
            }

            var message = new Message(Encoding.UTF8.GetBytes(payload))
            {
                ContentType = "application/json"
            };

            if (!string.IsNullOrEmpty(subject))
            {
                message.Label = subject;
            }

            await _topicClient.SendAsync(message).ConfigureAwait(false);
        }

        private static string BuildConnectionString(string serviceBusNamespace, string keyName, string key)
        {
            if (string.IsNullOrEmpty(serviceBusNamespace))
            {
                throw new ArgumentNullException(nameof(serviceBusNamespace));
            }

            if (string.IsNullOrEmpty(keyName))
            {
                throw new ArgumentNullException(nameof(keyName));
            }

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            return $"Endpoint=sb://{serviceBusNamespace}.servicebus.windows.net/;SharedAccessKeyName={keyName};SharedAccessKey={key}";
        }

        public void Dispose()
        {
            _topicClient?.CloseAsync().GetAwaiter().GetResult();
        }
    }
}
