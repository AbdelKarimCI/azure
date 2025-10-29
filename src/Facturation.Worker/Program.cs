using System.Threading.Tasks;
using Facturation.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Facturation.Worker;

public static class Program
{
    public static async Task Main()
    {
        IHost host = new HostBuilder()
            .ConfigureAppConfiguration((context, builder) =>
            {
                builder
                    .SetBasePath(context.HostingEnvironment.ContentRootPath)
                    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                    .AddEnvironmentVariables();
            })
            .ConfigureFunctionsWorkerDefaults()
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton(context.Configuration);
                services.AddAzureInfrastructure(context.Configuration);
                services.AddScoped<IFactureProvider, RepositoryFactureProvider>();
            })
            .Build();

        await host.RunAsync().ConfigureAwait(false);
    }
}
