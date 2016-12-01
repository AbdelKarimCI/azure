using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;

namespace Facturation.Infrastructure.Storage
{
    /// <summary>
    /// Implementation basee sur Azure Blob Storage.
    /// </summary>
    public class AzureAttachmentStorage : IAttachmentStorage, IAzureInitializable
    {
        private readonly CloudBlobContainer _container;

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

            CloudStorageAccount account = CloudStorageAccount.Parse(connectionString);
            CloudBlobClient client = account.CreateCloudBlobClient();
            _container = client.GetContainerReference(containerName.ToLowerInvariant());
        }

        public async Task InitializeAsync()
        {
            await _container.CreateIfNotExistsAsync();
            BlobContainerPermissions permissions = new BlobContainerPermissions
            {
                PublicAccess = BlobContainerPublicAccessType.Off
            };
            await _container.SetPermissionsAsync(permissions);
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
            CloudBlockBlob blob = _container.GetBlockBlobReference(blobName);
            await blob.UploadFromStreamAsync(content);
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
            CloudBlockBlob blob = _container.GetBlockBlobReference(blobName);
            MemoryStream stream = new MemoryStream();
            await blob.DownloadToStreamAsync(stream);
            stream.Position = 0;
            return stream;
        }

        private static string BuildBlobName(string factureNumero, string fileName)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}/{1}", factureNumero.ToLowerInvariant(), fileName);
        }
    }
}
