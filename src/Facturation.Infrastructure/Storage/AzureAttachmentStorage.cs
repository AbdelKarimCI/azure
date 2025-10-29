using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Facturation.Infrastructure.Storage
{
    /// <summary>
    /// Implementation basee sur Azure Blob Storage.
    /// </summary>
    public class AzureAttachmentStorage : IAttachmentStorage, IAzureInitializable
    {
        private readonly BlobContainerClient _container;

        public AzureAttachmentStorage(string connectionString, string containerName)
        {
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new ArgumentNullException(nameof(connectionString));
            }

            if (string.IsNullOrEmpty(containerName))
            {
                throw new ArgumentNullException(nameof(containerName));
            }

            _container = new BlobContainerClient(connectionString, containerName.ToLowerInvariant());
        }

        public async Task InitializeAsync()
        {
            await _container.CreateIfNotExistsAsync(PublicAccessType.None).ConfigureAwait(false);
            await _container.SetAccessPolicyAsync(PublicAccessType.None).ConfigureAwait(false);
        }

        public async Task<string> UploadAsync(string factureNumero, string fileName, Stream content)
        {
            if (string.IsNullOrEmpty(factureNumero))
            {
                throw new ArgumentNullException(nameof(factureNumero));
            }

            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentNullException(nameof(fileName));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            string blobName = BuildBlobName(factureNumero, fileName);
            BlobClient blob = _container.GetBlobClient(blobName);
            await blob.UploadAsync(content, overwrite: true).ConfigureAwait(false);
            return blob.Uri.ToString();
        }

        public async Task<Stream> DownloadAsync(string factureNumero, string fileName)
        {
            if (string.IsNullOrEmpty(factureNumero))
            {
                throw new ArgumentNullException(nameof(factureNumero));
            }

            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentNullException(nameof(fileName));
            }

            string blobName = BuildBlobName(factureNumero, fileName);
            BlobClient blob = _container.GetBlobClient(blobName);
            MemoryStream stream = new MemoryStream();
            await blob.DownloadToAsync(stream).ConfigureAwait(false);
            stream.Position = 0;
            return stream;
        }

        private static string BuildBlobName(string factureNumero, string fileName)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}/{1}", factureNumero.ToLowerInvariant(), fileName);
        }
    }
}
