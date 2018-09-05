using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Facturation.Domain;
using Microsoft.Azure.Search;
using Microsoft.Azure.Search.Models;

namespace Facturation.Infrastructure.Search
{
    public class AzureSearchIndexer : ISearchIndexer, IDisposable
    {
        private readonly ISearchIndexClient _indexClient;

        public AzureSearchIndexer(string serviceName, string indexName, string apiKey, string apiVersion = null)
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

            var credentials = new SearchCredentials(apiKey);
            var serviceClient = new SearchServiceClient(serviceName, credentials);
            _indexClient = serviceClient.Indexes.GetClient(indexName);
        }

        public Task IndexFactureAsync(Facture facture)
        {
            if (facture == null)
            {
                throw new ArgumentNullException(nameof(facture));
            }

            Document document = BuildDocument(facture);
            var batch = IndexBatch.MergeOrUpload(new[] { document });
            return _indexClient.Documents.IndexAsync(batch);
        }

        public Task DeleteFactureAsync(string factureNumero)
        {
            if (string.IsNullOrEmpty(factureNumero))
            {
                throw new ArgumentNullException(nameof(factureNumero));
            }

            var batch = IndexBatch.Delete("numero", new[] { factureNumero });
            return _indexClient.Documents.IndexAsync(batch);
        }

        private static Document BuildDocument(Facture facture)
        {
            var document = new Document
            {
                ["numero"] = facture.Numero,
                ["clientIdentifiant"] = facture.Client.Identifiant,
                ["clientNom"] = facture.Client.Nom,
                ["total"] = facture.TotalHT,
                ["dateEmission"] = facture.DateEmission
            };

            var produits = new List<Document>();
            foreach (DetailFacture detail in facture.Details)
            {
                produits.Add(new Document
                {
                    ["reference"] = detail.Produit.Reference,
                    ["designation"] = detail.Produit.Designation,
                    ["prix"] = detail.PrixUnitaire,
                    ["quantite"] = detail.Quantite
                });
            }

            document["produits"] = produits;
            return document;
        }

        public void Dispose()
        {
            (_indexClient as IDisposable)?.Dispose();
        }
    }
}
