using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace AIBabaG.Web.Services;

public class LocationService : ILocationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApiOptions _apiOptions;

    public LocationService(IHttpClientFactory httpClientFactory, IOptions<ApiOptions> apiOptions)
    {
        _httpClientFactory = httpClientFactory;
        _apiOptions = apiOptions.Value;
    }

    public async Task<LocationInsight> GetLocationAsync(HttpContext httpContext, CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient();
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();
        var baseUrl = _apiOptions.IpLocation.BaseUrl.TrimEnd('/');
        var url = string.IsNullOrWhiteSpace(remoteIp) ? $"{baseUrl}/json/" : $"{baseUrl}/{remoteIp}/json/";

        try
        {
            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<IpApiResponse>(stream, cancellationToken: cancellationToken);

            return new LocationInsight(
                payload?.City ?? "Your City",
                payload?.CountryName ?? "Your Country",
                payload?.Region ?? "Your Region",
                payload?.Latitude ?? 0,
                payload?.Longitude ?? 0);
        }
        catch
        {
            return new LocationInsight("Unknown City", "Unknown Country", "Unknown Region", 0, 0);
        }
    }

    private sealed class IpApiResponse
    {
        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("country_name")]
        public string? CountryName { get; set; }

        [JsonPropertyName("region")]
        public string? Region { get; set; }

        [JsonPropertyName("latitude")]
        public double? Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double? Longitude { get; set; }
    }
}
