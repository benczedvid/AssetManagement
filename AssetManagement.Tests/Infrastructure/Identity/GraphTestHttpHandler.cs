using System.Net;
using System.Text;
using Microsoft.Graph;
using Microsoft.Kiota.Abstractions.Authentication;

namespace AssetManagement.Tests.Infrastructure.Identity
{
    /// <summary>
    /// Answers Microsoft Graph requests with canned JSON, matched by path and query prefix.
    /// </summary>
    internal sealed class GraphTestHttpHandler : HttpMessageHandler
    {
        private readonly List<(string Prefix, HttpStatusCode Status, string Body)> _responses = [];

        public List<string> RequestedUrls { get; } = [];

        public GraphTestHttpHandler Respond(string pathAndQueryPrefix, string json, HttpStatusCode status = HttpStatusCode.OK)
        {
            _responses.Add((pathAndQueryPrefix, status, json));
            return this;
        }

        public GraphServiceClient CreateClient()
        {
            var httpClient = new HttpClient(this);

            return new GraphServiceClient(httpClient, new AnonymousAuthenticationProvider(), "https://graph.test/v1.0");
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var pathAndQuery = Uri.UnescapeDataString(request.RequestUri!.PathAndQuery);
            RequestedUrls.Add(pathAndQuery);

            // The longest matching prefix wins.
            var match = _responses
                .Where(response => pathAndQuery.StartsWith(response.Prefix, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(response => response.Prefix.Length)
                .FirstOrDefault();

            if (match.Prefix is null)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent("{\"error\":{\"code\":\"Request_ResourceNotFound\",\"message\":\"not found\"}}", Encoding.UTF8, "application/json")
                });
            }

            return Task.FromResult(new HttpResponseMessage(match.Status)
            {
                Content = new StringContent(match.Body, Encoding.UTF8, "application/json")
            });
        }
    }
}
