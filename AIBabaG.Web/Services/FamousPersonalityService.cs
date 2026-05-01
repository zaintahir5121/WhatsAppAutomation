using System.Text.Json;
using System.Text.Json.Serialization;
using AIBabaG.Web.ViewModels;

namespace AIBabaG.Web.Services;

public class FamousPersonalityService : IFamousPersonalityService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public FamousPersonalityService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<(List<FamousPersonalityViewModel> living, List<FamousPersonalityViewModel> historical)> BuildPersonalitiesAsync(
        string zodiacSign,
        CancellationToken cancellationToken = default)
    {
        var livingTask = SearchWikipediaAsync($"{zodiacSign} celebrity", $"Your {zodiacSign} energy resonates with bold self-expression.", cancellationToken);
        var historicalTask = SearchWikipediaAsync($"{zodiacSign} historical figure", "Your chart suggests similar courage to leave a mark.", cancellationToken);

        await Task.WhenAll(livingTask, historicalTask);

        var living = livingTask.Result;
        var historical = historicalTask.Result;

        if (living.Count == 0)
        {
            living = BuildFallback(zodiacSign, true);
        }

        if (historical.Count == 0)
        {
            historical = BuildFallback(zodiacSign, false);
        }

        return (living, historical);
    }

    private async Task<List<FamousPersonalityViewModel>> SearchWikipediaAsync(
        string query,
        string connectionLine,
        CancellationToken cancellationToken)
    {
        var endpoint = "https://en.wikipedia.org/w/api.php";
        var url = $"{endpoint}?action=query&format=json&generator=search&gsrsearch={Uri.EscapeDataString(query)}&gsrlimit=3&prop=pageimages|extracts&exintro=1&explaintext=1&piprop=thumbnail&pithumbsize=280";

        var client = _httpClientFactory.CreateClient();

        try
        {
            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<WikipediaResponse>(stream, cancellationToken: cancellationToken);

            var pages = payload?.Query?.Pages?.Values
                .Where(p => !string.IsNullOrWhiteSpace(p.Title))
                .Take(3)
                .Select(p => new FamousPersonalityViewModel
                {
                    Name = p.Title!,
                    Story = BuildStoryLine(p.Extract),
                    Connection = connectionLine,
                    PhotoUrl = p.Thumbnail?.Source ?? BuildAvatar(p.Title!)
                })
                .ToList() ?? new List<FamousPersonalityViewModel>();

            return pages;
        }
        catch
        {
            return new List<FamousPersonalityViewModel>();
        }
    }

    private static string BuildStoryLine(string? extract)
    {
        if (string.IsNullOrWhiteSpace(extract))
        {
            return "Known for transforming curiosity into cultural impact.";
        }

        var sentence = extract.Split('.', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim();
        if (string.IsNullOrWhiteSpace(sentence))
        {
            return "Known for transforming curiosity into cultural impact.";
        }

        return sentence.Length > 120 ? sentence[..120] + "..." : sentence + ".";
    }

    private static List<FamousPersonalityViewModel> BuildFallback(string zodiacSign, bool living)
    {
        var defaults = living
            ? new[] { "Taylor Swift", "Keanu Reeves", "Adele" }
            : new[] { "Marie Curie", "Leonardo da Vinci", "Maya Angelou" };

        return defaults.Select(name => new FamousPersonalityViewModel
        {
            Name = name,
            Story = "A timeless reminder that curiosity can shape history.",
            Connection = $"Your {zodiacSign} rhythm aligns with this spirit of reinvention.",
            PhotoUrl = BuildAvatar(name)
        }).ToList();
    }

    private static string BuildAvatar(string name)
    {
        var normalized = Uri.EscapeDataString(name);
        return $"https://ui-avatars.com/api/?name={normalized}&background=1d1b4b&color=fff&size=256&format=png&rounded=true&bold=true";
    }

    private sealed class WikipediaResponse
    {
        [JsonPropertyName("query")]
        public WikipediaQuery? Query { get; set; }
    }

    private sealed class WikipediaQuery
    {
        [JsonPropertyName("pages")]
        public Dictionary<string, WikipediaPage>? Pages { get; set; }
    }

    private sealed class WikipediaPage
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("extract")]
        public string? Extract { get; set; }

        [JsonPropertyName("thumbnail")]
        public WikipediaThumbnail? Thumbnail { get; set; }
    }

    private sealed class WikipediaThumbnail
    {
        [JsonPropertyName("source")]
        public string? Source { get; set; }
    }
}
