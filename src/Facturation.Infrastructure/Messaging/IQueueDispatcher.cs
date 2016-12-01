using System.Threading.Tasks;

namespace Facturation.Infrastructure.Messaging
{
    /// <summary>
    /// File d'attente légère (Azure Storage Queue) pour orchestrer les traitements différés.
    /// </summary>
    public interface IQueueDispatcher
    {
        Task EnqueueAsync(string message);
    }
}
