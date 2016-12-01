using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Facturation.Infrastructure.Security
{
    /// <summary>
    /// Accès à Azure Key Vault via REST et Azure AD (ajout client credentials).
    /// </summary>
    public class AzureKeyVaultSecretProvider : ISecretProvider, IDisposable
    {
        private readonly string _tenantId;
        private readonly string _clientId;
        private readonly string _clientSecret;
        private readonly string _vaultUrl;
        private readonly HttpClient _httpClient;

        public AzureKeyVaultSecretProvider(string vaultUrl, string tenantId, string clientId, string clientSecret)
        {
            if (string.IsNullOrEmpty(vaultUrl))
            {
                throw new ArgumentNullException(nameof(vaultUrl));
            }

            if (string.IsNullOrEmpty(tenantId))
            {
                throw new ArgumentNullException(nameof(tenantId));
            }

            if (string.IsNullOrEmpty(clientId))
            {
                throw new ArgumentNullException(nameof(clientId));
            }

            if (string.IsNullOrEmpty(clientSecret))
            {
                throw new ArgumentNullException(nameof(clientSecret));
            }

            _tenantId = tenantId;
            _clientId = clientId;
            _clientSecret = clientSecret;
            _vaultUrl = vaultUrl.TrimEnd('/');
            _httpClient = new HttpClient();
        }

        public async Task<string> GetSecretAsync(string secretName)
        {
            if (string.IsNullOrEmpty(secretName))
            {
                throw new ArgumentNullException(nameof(secretName));
            }

            string accessToken = await AcquireTokenAsync().ConfigureAwait(false);
            string secretEndpoint = string.Format("{0}/secrets/{1}?api-version=2016-10-01", _vaultUrl, secretName);
            using (var request = new HttpRequestMessage(HttpMethod.Get, secretEndpoint))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
                HttpResponseMessage response = await _httpClient.SendAsync(request).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    throw new InvalidOperationException("Récupération du secret KeyVault échouée: " + response.StatusCode + " - " + body);
                }

                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                JObject parsed = JObject.Parse(json);
                return parsed["value"]?.ToString();
            }
        }

        private async Task<string> AcquireTokenAsync()
        {
            string tokenEndpoint = string.Format("https://login.microsoftonline.com/{0}/oauth2/token", _tenantId);
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type", "client_credentials"),
                new KeyValuePair<string, string>("client_id", _clientId),
                new KeyValuePair<string, string>("client_secret", _clientSecret),
                new KeyValuePair<string, string>("resource", "https://vault.azure.net")
            });

            HttpResponseMessage response = await _httpClient.PostAsync(tokenEndpoint, content).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw new InvalidOperationException("Authentification Azure AD échouée: " + response.StatusCode + " - " + body);
            }

            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            JObject parsed = JObject.Parse(json);
            return parsed["access_token"]?.ToString();
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
