using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace AIBabaG.Web.Services;

public class HuggingFaceService : IHuggingFaceService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApiOptions _apiOptions;

    public HuggingFaceService(IHttpClientFactory httpClientFactory, IOptions<ApiOptions> apiOptions)
    {
        _httpClientFactory = httpClientFactory;
        _apiOptions = apiOptions.Value;
    }

    public async Task<string> GenerateCosmicLineAsync(string prompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiOptions.HuggingFace.ApiKey))
        {
            return BuildFallback(prompt);
        }

        var endpoint = $"https://api-inference.huggingface.co/models/{_apiOptions.HuggingFace.Model}";
        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiOptions.HuggingFace.ApiKey);

        var payload = JsonSerializer.Serialize(new { inputs = prompt, options = new { wait_for_model = true } });

        try
        {
            using var response = await client.PostAsync(endpoint, new StringContent(payload, Encoding.UTF8, "application/json"), cancellationToken);
            response.EnsureSuccessStatusCode();

            var raw = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = JsonSerializer.Deserialize<List<HfGeneration>>(raw);
            var generated = parsed?.FirstOrDefault()?.GeneratedText;

            return string.IsNullOrWhiteSpace(generated) ? BuildFallback(prompt) : generated.Trim();
        }
        catch
        {
            return BuildFallback(prompt);
        }
    }

    private static string BuildFallback(string prompt)
    {
        var seed = Math.Abs(prompt.GetHashCode());
        var lines = new[]
        {
            "Your aura is tuned for brave, tiny moves.",
            "The stars suggest joy through curiosity today.",
            "Energy high: protect your peace and your playlist.",
            "You are grounded, glowing, and ready for surprises."
        };

        return lines[seed % lines.Length];
    }

    private sealed class HfGeneration
    {
        [JsonPropertyName("generated_text")]
        public string? GeneratedText { get; set; }
    }
}
