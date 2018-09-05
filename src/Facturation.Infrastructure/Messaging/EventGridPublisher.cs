using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Azure.EventGrid;
using Microsoft.Azure.EventGrid.Models;
using Newtonsoft.Json.Linq;

namespace Facturation.Infrastructure.Messaging
{
    public class EventGridPublisher : IEventPublisher
    {
        private readonly EventGridClient _client;
        private readonly string _topicHostname;

        public EventGridPublisher(string topicEndpoint, string topicKey)
        {
            if (string.IsNullOrEmpty(topicEndpoint))
            {
                throw new ArgumentNullException(nameof(topicEndpoint));
            }

            if (string.IsNullOrEmpty(topicKey))
            {
                throw new ArgumentNullException(nameof(topicKey));
            }

            _topicHostname = new Uri(topicEndpoint).Host;
            var credentials = new TopicCredentials(topicKey);
            _client = new EventGridClient(credentials);
        }

        public Task PublishAsync(string subject, string payload)
        {
            if (string.IsNullOrEmpty(payload))
            {
                throw new ArgumentNullException(nameof(payload));
            }

            var data = JObject.Parse(payload);
            var events = new List<EventGridEvent>
            {
                new EventGridEvent
                {
                    Id = Guid.NewGuid().ToString(),
                    EventTime = DateTime.UtcNow,
                    EventType = string.IsNullOrEmpty(subject) ? "facturation.event" : subject,
                    Subject = subject ?? "facturation",
                    Data = data,
                    DataVersion = "1.0"
                }
            };

            return _client.PublishEventsAsync(_topicHostname, events);
        }
    }
}
