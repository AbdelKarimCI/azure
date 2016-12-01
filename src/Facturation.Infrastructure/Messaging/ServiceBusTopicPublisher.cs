using System;
using System.Globalization;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Facturation.Infrastructure.Messaging
{
    /// <summary>
    /// Publication Service Bus via l'API REST (supportée pour .NET Core).
    /// </summary>
    public class ServiceBusTopicPublisher : IEventPublisher, IDisposable
    {
        private readonly string _keyName;
        private readonly string _key;
        private readonly string _endpoint;
        private readonly HttpClient _httpClient;

        public ServiceBusTopicPublisher(string serviceBusNamespace, string topicName, string keyName, string key)
        {
            if (string.IsNullOrEmpty(serviceBusNamespace))
            {
                throw new ArgumentNullException(nameof(serviceBusNamespace));
            }

            if (string.IsNullOrEmpty(topicName))
            {
                throw new ArgumentNullException(nameof(topicName));
            }

            if (string.IsNullOrEmpty(keyName))
            {
                throw new ArgumentNullException(nameof(keyName));
            }

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            _keyName = keyName;
            _key = key;
            _endpoint = string.Format(CultureInfo.InvariantCulture, "https://{0}.servicebus.windows.net/{1}/messages", serviceBusNamespace, topicName);
            _httpClient = new HttpClient();
        }

        public async Task PublishAsync(string subject, string payload)
        {
            if (string.IsNullOrEmpty(payload))
            {
                throw new ArgumentNullException(nameof(payload));
            }

            string sasToken = BuildSasToken(_endpoint, _keyName, _key, TimeSpan.FromMinutes(10));

            using (var request = new HttpRequestMessage(HttpMethod.Post, _endpoint))
            {
                request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                request.Headers.Add("Authorization", sasToken);
                if (!string.IsNullOrEmpty(subject))
                {
                    request.Headers.Add("BrokerProperties", "{\"Label\":\"" + subject + "\"}");
                }

                HttpResponseMessage response = await _httpClient.SendAsync(request).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    throw new InvalidOperationException("Publication Service Bus échouée: " + response.StatusCode + " - " + body);
                }
            }
        }

        private static string BuildSasToken(string resourceUri, string keyName, string key, TimeSpan ttl)
        {
            string expiry = ((long)(DateTime.UtcNow.Add(ttl) - new DateTime(1970, 1, 1)).TotalSeconds).ToString(CultureInfo.InvariantCulture);
            string stringToSign = Uri.EscapeDataString(resourceUri.ToLowerInvariant()) + "\n" + expiry;
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key)))
            {
                string signature = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(stringToSign)));

                return string.Format(
                    CultureInfo.InvariantCulture,
                    "SharedAccessSignature sr={0}&sig={1}&se={2}&skn={3}",
                    Uri.EscapeDataString(resourceUri.ToLowerInvariant()),
                    Uri.EscapeDataString(signature),
                    expiry,
                    Uri.EscapeDataString(keyName));
            }
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
