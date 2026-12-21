using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Plex.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Plex.HttpClients;

/// <inheritdoc cref="IPlexOpenApiHttpClient" />
public sealed class PlexOpenApiHttpClient : IPlexOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;

    private static readonly Uri _prodBaseUrl = new("http://localhost:32400", UriKind.Absolute);

    public PlexOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(nameof(PlexOpenApiHttpClient), _config, static config =>
        {
            Uri baseAddress = config["Plex:ClientBaseUrl"] is { } url ? new Uri(url, UriKind.Absolute) : _prodBaseUrl;

            var apiKey = config.GetStringStrict("Plex:ApiKey");
            string authHeaderName = config["Plex:AuthHeaderName"] ?? "X-Plex-Token";
            string? authHeaderValueTemplate = config["Plex:AuthHeaderValueTemplate"];
            string authHeaderValue = authHeaderValueTemplate is null or "{token}" ? apiKey : authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = baseAddress,
                AllowAutoRedirect = false,
                DelegatingHandlerFactories = [() => new PlexAuthenticationHandler(authHeaderName, authHeaderValue, baseAddress)]
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
