using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Facturation.Domain;
using Facturation.Infrastructure;
using Facturation.Infrastructure.Audit;
using Facturation.Infrastructure.Messaging;
using Facturation.Infrastructure.Search;
using Facturation.Infrastructure.Security;
using Facturation.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Facturation.Worker.IntegrationTests;

public class QueueWorkerFunctionIntegrationTests
{
    [Fact]
    public async Task Process_facture_changed_message_triggers_all_dependencies()
    {
        // Arrange
        Facture facture = BuildFacture();

        var configurationValues = new Dictionary<string, string>
        {
            ["Facturation:Provider"] = "InMemory",
            ["Facturation:Database"] = "integration-tests",
            ["FacturationQueueName"] = "facturation-tasks",
            ["Azure:QueueName"] = "facturation-tasks"
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationValues)
            .Build();

        var azureOptions = new AzureOptions
        {
            QueueName = "facturation-tasks"
        };

        var searchIndexer = new TestSearchIndexer();
        var eventPublisher = new TestEventPublisher();
        var auditWriter = new TestAuditWriter();
        var initializable = new TestInitializable();
        var factureProvider = new TestFactureProvider(facture);

        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddSingleton(azureOptions);
        services.AddSingleton<ISearchIndexer>(searchIndexer);
        services.AddSingleton<IEventPublisher>(eventPublisher);
        services.AddSingleton<IAuditWriter>(auditWriter);
        services.AddSingleton<ISecretProvider, NullSecretProvider>();
        services.AddSingleton<IFactureProvider>(factureProvider);
        services.AddLogging();

        ServiceProvider serviceProvider = services.BuildServiceProvider();
        var scopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
        var logger = NullLogger<QueueWorkerFunction>.Instance;

        var function = new QueueWorkerFunction(
            scopeFactory,
            configuration,
            azureOptions,
            logger,
            new IAzureInitializable[] { initializable });

        string queueMessage = JsonConvert.SerializeObject(new
        {
            type = "facture-changed",
            factureNumero = "F0001"
        });

        // Act
        await function.RunAsync(queueMessage, CancellationToken.None).ConfigureAwait(false);

        // Assert
        Assert.True(initializable.WasCalled);
        Assert.Single(searchIndexer.Factures);
        Assert.Equal("F0001", searchIndexer.Factures[0].Numero);

        Assert.Single(eventPublisher.Messages);
        (string subject, string payload) = eventPublisher.Messages[0];
        Assert.Equal("InvoiceProcessed", subject);
        JObject eventContent = JObject.Parse(payload);
        Assert.Equal("F0001", eventContent["Numero"]?.Value<string>(), StringComparer.OrdinalIgnoreCase);
        Assert.True(eventContent["TotalHT"]?.Value<decimal>() > 0);

        Assert.Contains(auditWriter.Entries, entry =>
        {
            JObject auditPayload = JObject.FromObject(entry.payload);
            return entry.category == "factures-worker" &&
                   auditPayload["type"]?.Value<string>() == "InvoiceProcessed";
        });
    }

    private static Facture BuildFacture()
    {
        var client = new Client("C0001", "Client Démo", "client@example.com");
        var facture = new Facture("F0001", DateTime.UtcNow, client);
        var produit = new Produit("P0001", "Produit de test", 10m);
        facture.AjouterDetail(new DetailFacture(produit, 2));
        return facture;
    }

    private sealed class TestSearchIndexer : ISearchIndexer
    {
        public List<Facture> Factures { get; } = new();
        public List<string> Deleted { get; } = new();

        public Task IndexFactureAsync(Facture facture)
        {
            Factures.Add(facture);
            return Task.CompletedTask;
        }

        public Task DeleteFactureAsync(string factureNumero)
        {
            Deleted.Add(factureNumero);
            return Task.CompletedTask;
        }
    }

    private sealed class TestEventPublisher : IEventPublisher
    {
        public List<(string subject, string payload)> Messages { get; } = new();

        public Task PublishAsync(string subject, string payload)
        {
            Messages.Add((subject, payload));
            return Task.CompletedTask;
        }
    }

    private sealed class TestAuditWriter : IAuditWriter
    {
        public List<(string category, object payload)> Entries { get; } = new();

        public Task WriteAsync(string category, object payload)
        {
            Entries.Add((category, payload));
            return Task.CompletedTask;
        }
    }

    private sealed class TestInitializable : IAzureInitializable
    {
        public bool WasCalled { get; private set; }

        public Task InitializeAsync()
        {
            WasCalled = true;
            return Task.CompletedTask;
        }
    }

    private sealed class TestFactureProvider : IFactureProvider
    {
        private readonly Facture _facture;

        public TestFactureProvider(Facture facture)
        {
            _facture = facture ?? throw new ArgumentNullException(nameof(facture));
        }

        public Task<Facture> GetFactureAsync(string numero)
        {
            if (string.Equals(_facture.Numero, numero, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(_facture);
            }

            return Task.FromResult<Facture>(null);
        }
    }
}

