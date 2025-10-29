using System.Threading.Tasks;
using Facturation.Domain;

namespace Facturation.Worker;

public interface IFactureProvider
{
    Task<Facture> GetFactureAsync(string numero);
}
