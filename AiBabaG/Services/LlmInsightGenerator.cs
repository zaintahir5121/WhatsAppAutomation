using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiBabaG.Models;
using Microsoft.Extensions.Options;

namespace AiBabaG.Services;

/// <summary>
/// Generates the dashboard reading by calling an open-source LLM.
/// Forces JSON output via the chat-completions/Ollama JSON mode.
/// On any failure, falls back to TemplateInsightGenerator (still per-user/per-day).
/// </summary>
public class LlmInsightGenerator : IInsightGenerator
{
    private readonly HttpClient _http;
    private readonly AiBabaOptions _opt;
    private readonly TemplateInsightGenerator _fallback;
    private readonly ILogger<LlmInsightGenerator> _logger;

    public LlmInsightGenerator(
        HttpClient http,
        IOptions<AiBabaOptions> opt,
        TemplateInsightGenerator fallback,
        ILogger<LlmInsightGenerator> logger)
    {
        _http = http;
        _opt = opt.Value;
        _fallback = fallback;
        _logger = logger;
        _http.Timeout = TimeSpan.FromSeconds(Math.Max(15, _opt.TimeoutSeconds * 2));
        if (!string.IsNullOrWhiteSpace(_opt.ApiKey))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _opt.ApiKey);
    }

    public async Task<(InsightReport report, string source)> GenerateAsync(
        UserProfile user, AstroProfile astro, IReadOnlyList<FamousPerson> twins, CancellationToken ct = default)
    {
        var provider = (_opt.Provider ?? "template").Trim().ToLowerInvariant();
        if (provider is "template" or "")
            return await _fallback.GenerateAsync(user, astro, twins, ct);

        try
        {
            var prompt = BuildPrompt(user, astro);

            string? json = provider switch
            {
                "ollama" => await CallOllamaAsync(prompt, ct),
                "openai-compatible" => await CallOpenAiCompatibleAsync(prompt, ct),
                _ => null
            };

            if (string.IsNullOrWhiteSpace(json))
                return await _fallback.GenerateAsync(user, astro, twins, ct);

            var parsed = TryParseInsightJson(json!, astro);
            if (parsed is null)
                return await _fallback.GenerateAsync(user, astro, twins, ct);

            parsed.Astro = astro;
            parsed.FamousTwins = twins.Take(12).ToList();
            return (parsed, "llm");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Insight LLM call failed; using template fallback.");
            return await _fallback.GenerateAsync(user, astro, twins, ct);
        }
    }

    private static string BuildPrompt(UserProfile u, AstroProfile a) =>
$@"You are 'AI Baba', a witty, kind, slightly cheeky Indian astrology + numerology guru.
Generate a fully personalised daily reading for THIS specific user, for today.
Be light, fun, gentle. No medical / legal / financial advice.
Use Hinglish sparingly only if natural ('beta', 'baba', 'ji'). 0-2 emojis max per field.

USER:
- Name: {u.Name}
- Email: {u.Email}
- Date of birth: {u.BirthDate:yyyy-MM-dd}
- Western sign: {a.ZodiacSign} ({a.Element}, ruler {a.RulingPlanet}, {a.Modality})
- Chinese zodiac: {a.ChineseZodiac}
- Life path number: {a.LifePathNumber}
- Lucky color/day/number: {a.LuckyColor} / {a.LuckyDay} / {a.LuckyNumber}
- Date today (UTC): {DateTime.UtcNow:yyyy-MM-dd ddd}

Return STRICT JSON exactly matching this schema (no extra keys, no prose, no markdown fences):
{{
  ""dailyRoast"": string (1-2 sentences, playful roast),
  ""dailyAdvice"": string (1-2 sentences, practical tip for TODAY),
  ""dailyMantra"": string (one line, affirmation),
  ""funFacts"": [string, string, string],
  ""career"":        {{ ""score"": int 50-95, ""headline"": string, ""detail"": string, ""futureForecast"": string, ""funnyTip"": string }},
  ""health"":        {{ ""score"": int 50-95, ""headline"": string, ""detail"": string, ""futureForecast"": string, ""funnyTip"": string }},
  ""wealth"":        {{ ""score"": int 50-95, ""headline"": string, ""detail"": string, ""futureForecast"": string, ""funnyTip"": string }},
  ""education"":     {{ ""score"": int 50-95, ""headline"": string, ""detail"": string, ""futureForecast"": string, ""funnyTip"": string }},
  ""relationships"": {{ ""score"": int 50-95, ""headline"": string, ""detail"": string, ""futureForecast"": string, ""funnyTip"": string }},
  ""growth"":        {{ ""score"": int 50-95, ""headline"": string, ""detail"": string, ""futureForecast"": string, ""funnyTip"": string }},
  ""travel"":        {{ ""score"": int 50-95, ""headline"": string, ""detail"": string, ""futureForecast"": string, ""funnyTip"": string }}
}}

Make EVERY string specific to this user (mention their sign / planet / life-path / name where natural).
Output ONLY the JSON object.";

    private async Task<string?> CallOllamaAsync(string prompt, CancellationToken ct)
    {
        var url = $"{_opt.Endpoint.TrimEnd('/')}/api/chat";
        var body = new
        {
            model = _opt.Model,
            messages = new object[]
            {
                new { role = "system", content = "You are AI Baba, a fun astrology guru. You ONLY output strict JSON when asked." },
                new { role = "user", content = prompt }
            },
            stream = false,
            format = "json",
            options = new { temperature = 0.85 }
        };

        using var resp = await _http.PostAsJsonAsync(url, body, ct);
        resp.EnsureSuccessStatusCode();
        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (doc.RootElement.TryGetProperty("message", out var m) &&
            m.TryGetProperty("content", out var c))
            return c.GetString();
        return null;
    }

    private async Task<string?> CallOpenAiCompatibleAsync(string prompt, CancellationToken ct)
    {
        var url = $"{_opt.Endpoint.TrimEnd('/')}/v1/chat/completions";
        var body = new
        {
            model = _opt.Model,
            messages = new object[]
            {
                new { role = "system", content = "You are AI Baba, a fun astrology guru. You ONLY output strict JSON when asked." },
                new { role = "user", content = prompt }
            },
            temperature = 0.85,
            response_format = new { type = "json_object" }
        };

        using var resp = await _http.PostAsJsonAsync(url, body, ct);
        resp.EnsureSuccessStatusCode();
        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (doc.RootElement.TryGetProperty("choices", out var ch) && ch.GetArrayLength() > 0)
        {
            var first = ch[0];
            if (first.TryGetProperty("message", out var msg) &&
                msg.TryGetProperty("content", out var content))
                return content.GetString();
        }
        return null;
    }

    private static InsightReport? TryParseInsightJson(string raw, AstroProfile astro)
    {
        try
        {
            var s = raw.Trim();
            // Some local LLMs wrap with ```json ... ```. Strip if present.
            if (s.StartsWith("```"))
            {
                var first = s.IndexOf('\n');
                if (first > 0) s = s[(first + 1)..];
                if (s.EndsWith("```")) s = s[..^3];
                s = s.Trim();
            }

            var parsed = JsonSerializer.Deserialize<LlmReportDto>(s, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = JsonNumberHandling.AllowReadingFromString
            });
            if (parsed is null) return null;

            var report = new InsightReport
            {
                Astro = astro,
                DailyRoast = parsed.DailyRoast ?? "",
                DailyAdvice = parsed.DailyAdvice ?? "",
                DailyMantra = parsed.DailyMantra ?? "",
                FunFacts = parsed.FunFacts ?? new List<string>(),
                Career = ToInsight(parsed.Career, "Career", "💼"),
                Health = ToInsight(parsed.Health, "Health", "🧘"),
                Wealth = ToInsight(parsed.Wealth, "Wealth", "💰"),
                Education = ToInsight(parsed.Education, "Education", "📚"),
                Relationships = ToInsight(parsed.Relationships, "Relationships", "💞"),
                Growth = ToInsight(parsed.Growth, "Personal Growth", "🌱"),
                Travel = ToInsight(parsed.Travel, "Travel", "✈️"),
                Family = ToInsight(parsed.Family, "Family", "🏡"),
            };

            if (string.IsNullOrWhiteSpace(report.DailyRoast)) return null;
            return report;
        }
        catch
        {
            return null;
        }
    }

    private static DomainInsight ToInsight(LlmDomainDto? d, string name, string emoji)
    {
        if (d is null)
            return new DomainInsight { Domain = name, Emoji = emoji };
        return new DomainInsight
        {
            Domain = name,
            Emoji = emoji,
            Score = Math.Clamp(d.Score, 40, 99),
            Headline = d.Headline ?? "",
            Detail = d.Detail ?? "",
            FutureForecast = d.FutureForecast ?? "",
            FunnyTip = d.FunnyTip ?? ""
        };
    }

    private class LlmReportDto
    {
        [JsonPropertyName("dailyRoast")]   public string? DailyRoast { get; set; }
        [JsonPropertyName("dailyAdvice")]  public string? DailyAdvice { get; set; }
        [JsonPropertyName("dailyMantra")]  public string? DailyMantra { get; set; }
        [JsonPropertyName("funFacts")]     public List<string>? FunFacts { get; set; }

        public LlmDomainDto? Career { get; set; }
        public LlmDomainDto? Health { get; set; }
        public LlmDomainDto? Wealth { get; set; }
        public LlmDomainDto? Education { get; set; }
        public LlmDomainDto? Relationships { get; set; }
        public LlmDomainDto? Growth { get; set; }
        public LlmDomainDto? Travel { get; set; }
        public LlmDomainDto? Family { get; set; }
    }

    private class LlmDomainDto
    {
        public int Score { get; set; }
        public string? Headline { get; set; }
        public string? Detail { get; set; }
        [JsonPropertyName("futureForecast")] public string? FutureForecast { get; set; }
        [JsonPropertyName("funnyTip")]       public string? FunnyTip { get; set; }
    }
}
