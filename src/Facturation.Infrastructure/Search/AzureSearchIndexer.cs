using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Facturation.Domain;
using Newtonsoft.Json;

namespace Facturation.Infrastructure.Search
{
    /// <summary>
    /// Indexation via l'API REST d'Azure Search.
    /// </summary>
    public class AzureSearchIndexer : ISearchIndexer, IDisposable
    {
        private readonly string _endpoint;
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;

        public AzureSearchIndexer(string serviceName, string indexName, string apiKey, string apiVersion = "2016-09-01")
        {
            if (string.IsNullOrEmpty(serviceName))
            {
                throw new ArgumentNullException(nameof(serviceName));
            }

            if (string.IsNullOrEmpty(indexName))
            {
                throw new ArgumentNullException(nameof(indexName));
            }

            if (string.IsNullOrEmpty(apiKey))
            {
                throw new ArgumentNullException(nameof(apiKey));
            }

            _apiKey = apiKey;
            _endpoint = string.Format(
                CultureInfo.InvariantCulture,
                "https://{0}.search.windows.net/indexes/{1}/docs/index?api-version={2}",
                serviceName,
                indexName,
                string.IsNullOrEmpty(apiVersion) ? "2016-09-01" : apiVersion);

            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("api-key", _apiKey);
        }

        public Task IndexFactureAsync(Facture facture)
        {
            if (facture == null)
            {
                throw new ArgumentNullException(nameof(facture));
            }

            var payload = new
            {
                value = new[]
                {
                    new Dictionary<string, object>
                    {
                        { "@search.action", "upload" },
                        { "numero", facture.Numero },
                        { "clientIdentifiant", facture.Client.Identifiant },
                        { "clientNom", facture.Client.Nom },
                        { "total", facture.TotalHT },
                        { "dateEmission", facture.DateEmission },
                        { "produits", BuildProduits(facture) }
                    }
                }
            };

            return SendAsync(payload);
        }

        public Task DeleteFactureAsync(string factureNumero)
        {
            if (string.IsNullOrEmpty(factureNumero))
            {
                throw new ArgumentNullException(nameof(factureNumero));
            }

            var payload = new
            {
                value = new[]
                {
                    new Dictionary<string, object>
                    {
                        { "@search.action", "delete" },
                        { "numero", factureNumero }
                    }
                }
            };

            return SendAsync(payload);
        }

        private static IEnumerable<object> BuildProduits(Facture facture)
        {
            foreach (DetailFacture detail in facture.Details)
            {
                yield return new
                {
                    reference = detail.Produit.Reference,
                    designation = detail.Produit.Designation,
                    prix = detail.PrixUnitaire,
                    quantite = detail.Quantite
                };
            }
        }

        private async Task SendAsync(object payload)
        {
            string json = JsonConvert.SerializeObject(payload);
            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
            {
                HttpResponseMessage response = await _httpClient.PostAsync(_endpoint, content).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    throw new InvalidOperationException("Indexation Azure Search échouée: " + response.StatusCode + " - " + body);
                }
            }
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
