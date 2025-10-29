using System;
using System.Text;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;

namespace Facturation.Infrastructure.Messaging
{
    /// <summary>
    /// Publication Service Bus via le SDK .NET Standard (>= 2018).
    /// </summary>
    public class ServiceBusTopicPublisher : IEventPublisher, IAsyncDisposable, IDisposable
    {
        private readonly ServiceBusClient _client;
        private readonly ServiceBusSender _sender;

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

            _client = new ServiceBusClient(connectionString);
            _sender = _client.CreateSender(topicName);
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

            ServiceBusMessage message = new ServiceBusMessage(Encoding.UTF8.GetBytes(payload))
            {
                ContentType = "application/json"
            };

            if (!string.IsNullOrEmpty(subject))
            {
                message.Subject = subject;
            }

            await _sender.SendMessageAsync(message).ConfigureAwait(false);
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

        public ValueTask DisposeAsync() => DisposeAsyncCore();

        private async ValueTask DisposeAsyncCore()
        {
            if (_sender != null)
            {
                await _sender.DisposeAsync().ConfigureAwait(false);
            }

            if (_client != null)
            {
                await _client.DisposeAsync().ConfigureAwait(false);
            }
        }

        public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
