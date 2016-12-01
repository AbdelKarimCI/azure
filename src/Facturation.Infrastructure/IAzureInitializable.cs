using System.Threading.Tasks;

namespace Facturation.Infrastructure
{
    public interface IAzureInitializable
    {
        Task InitializeAsync();
    }
}
