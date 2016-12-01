using System.Threading.Tasks;

namespace Facturation.Infrastructure.Messaging
{
    /// <summary>
    /// Publication d'événements métier vers Azure Service Bus (topics/queues).
    /// </summary>
    public interface IEventPublisher
    {
        Task PublishAsync(string subject, string payload);
    }
}
