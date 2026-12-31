using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Orbit.Core
{
    public sealed class LocalAssistant : IDisposable
    {
        public const string Endpoint = "http://127.0.0.1:11434/api/chat";
        private readonly HttpClient client;

        public LocalAssistant(HttpMessageHandler handler = null)
        {
            client = new HttpClient(handler ?? new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false
            }) { Timeout = TimeSpan.FromSeconds(90) };
        }

        public async Task<string> PostAsync(string json, CancellationToken token)
        {
            using (var body = new StringContent(json, Encoding.UTF8, "application/json"))
            using (var response = await client.PostAsync(Endpoint, body, token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }

        public void Dispose() => client.Dispose();
    }
}
