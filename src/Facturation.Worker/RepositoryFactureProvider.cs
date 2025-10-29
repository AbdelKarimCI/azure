using System;
using System.Threading.Tasks;
using Facturation.Data;
using Facturation.Domain;

namespace Facturation.Worker;

public class RepositoryFactureProvider : IFactureProvider
{
    public Task<Facture> GetFactureAsync(string numero)
    {
        if (string.IsNullOrEmpty(numero))
        {
            throw new ArgumentNullException(nameof(numero));
        }

        FactureRepository repository = RepositoryFactory.CreateFactureRepository();
        return repository.GetByNumeroAsync(numero);
    }
}
