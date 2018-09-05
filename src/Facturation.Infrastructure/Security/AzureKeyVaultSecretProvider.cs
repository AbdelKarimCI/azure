using System;
using System.Threading.Tasks;
using Microsoft.Azure.KeyVault;
using Microsoft.Azure.Services.AppAuthentication;

namespace Facturation.Infrastructure.Security
{
    public class AzureKeyVaultSecretProvider : ISecretProvider, IDisposable
    {
        private readonly string _vaultUrl;
        private readonly KeyVaultClient _client;

        public AzureKeyVaultSecretProvider(AzureOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (string.IsNullOrEmpty(options.KeyVaultUrl))
            {
                throw new ArgumentNullException(nameof(options.KeyVaultUrl));
            }

            if (!options.UseManagedIdentity &&
                (string.IsNullOrEmpty(options.AadTenantId) ||
                 string.IsNullOrEmpty(options.AadClientId) ||
                 string.IsNullOrEmpty(options.AadClientSecret)))
            {
                throw new ArgumentException("ClientId, ClientSecret et TenantId sont requis lorsque UseManagedIdentity est false.");
            }

            _vaultUrl = options.KeyVaultUrl.TrimEnd('/');
            string connectionString = BuildConnectionString(options);
            AzureServiceTokenProvider tokenProvider = string.IsNullOrEmpty(connectionString)
                ? new AzureServiceTokenProvider()
                : new AzureServiceTokenProvider(connectionString);

            _client = new KeyVaultClient(async (authority, resource, scope) =>
                await tokenProvider.GetAccessTokenAsync(resource).ConfigureAwait(false));
        }

        public async Task<string> GetSecretAsync(string secretName)
        {
            if (string.IsNullOrEmpty(secretName))
            {
                throw new ArgumentNullException(nameof(secretName));
            }

            var secret = await _client.GetSecretAsync(_vaultUrl, secretName).ConfigureAwait(false);
            return secret.Value;
        }

        private static string BuildConnectionString(AzureOptions options)
        {
            if (options.UseManagedIdentity)
            {
                if (string.IsNullOrEmpty(options.ManagedIdentityClientId))
                {
                    return null;
                }

                return $"RunAs=App;AppId={options.ManagedIdentityClientId}";
            }

            return $"RunAs=App;AppId={options.AadClientId};TenantId={options.AadTenantId};AppKey={options.AadClientSecret}";
        }

        public void Dispose()
        {
            _client?.Dispose();
        }
    }
}
