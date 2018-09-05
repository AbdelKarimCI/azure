using System;
using System.Threading.Tasks;
using Microsoft.Azure.Documents;
using Microsoft.Azure.Documents.Client;

namespace Facturation.Infrastructure.Audit
{
    public class CosmosAuditWriter : IAuditWriter, IAzureInitializable, IDisposable
    {
        private readonly DocumentClient _client;
        private readonly string _databaseId;
        private readonly string _collectionId;
        private readonly Uri _collectionUri;

        public CosmosAuditWriter(string endpoint, string key, string databaseId, string collectionId)
        {
            if (string.IsNullOrEmpty(endpoint))
            {
                throw new ArgumentNullException(nameof(endpoint));
            }

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (string.IsNullOrEmpty(databaseId))
            {
                throw new ArgumentNullException(nameof(databaseId));
            }

            if (string.IsNullOrEmpty(collectionId))
            {
                throw new ArgumentNullException(nameof(collectionId));
            }

            _databaseId = databaseId;
            _collectionId = collectionId;
            _client = new DocumentClient(new Uri(endpoint), key);
            _collectionUri = UriFactory.CreateDocumentCollectionUri(_databaseId, _collectionId);
        }

        public async Task InitializeAsync()
        {
            await _client.CreateDatabaseIfNotExistsAsync(new Database { Id = _databaseId }).ConfigureAwait(false);
            await _client.CreateDocumentCollectionIfNotExistsAsync(
                UriFactory.CreateDatabaseUri(_databaseId),
                new DocumentCollection { Id = _collectionId },
                new RequestOptions { OfferThroughput = 400 }).ConfigureAwait(false);
        }

        public Task WriteAsync(string category, object payload)
        {
            if (string.IsNullOrEmpty(category))
            {
                throw new ArgumentNullException(nameof(category));
            }

            var document = new
            {
                id = Guid.NewGuid().ToString(),
                category,
                timestamp = DateTime.UtcNow,
                payload
            };

            return _client.CreateDocumentAsync(_collectionUri, document);
        }

        public void Dispose()
        {
            _client?.Dispose();
        }
    }
}
