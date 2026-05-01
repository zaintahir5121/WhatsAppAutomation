using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AiBabaG.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiBabaG.Services;

/// <summary>
/// Uses an open-source LLM via Ollama or any OpenAI-compatible /v1/chat/completions endpoint.
/// Falls back to TemplateAiBabaService on any failure so the app never breaks for the user.
/// </summary>
public class LlmAiBabaService : IAiBabaService
{
    private readonly HttpClient _http;
    private readonly AiBabaOptions _opt;
    private readonly TemplateAiBabaService _fallback;
    private readonly ILogger<LlmAiBabaService> _logger;

    public LlmAiBabaService(
        HttpClient http,
        IOptions<AiBabaOptions> opt,
        TemplateAiBabaService fallback,
        ILogger<LlmAiBabaService> logger)
    {
        _http = http;
        _opt = opt.Value;
        _fallback = fallback;
        _logger = logger;

        _http.Timeout = TimeSpan.FromSeconds(Math.Max(5, _opt.TimeoutSeconds));
        if (!string.IsNullOrWhiteSpace(_opt.ApiKey))
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _opt.ApiKey);
    }

    public async Task<ChatReplyVm> ReplyAsync(UserProfile user, AstroProfile astro, string userMessage,
        IReadOnlyList<ChatMessage> history, CancellationToken ct = default)
    {
        try
        {
            var provider = (_opt.Provider ?? "template").Trim().ToLowerInvariant();
            if (provider is "template" or "")
                return await _fallback.ReplyAsync(user, astro, userMessage, history, ct);

            var system = BuildSystemPrompt(user, astro);
            var msgs = new List<object> { new { role = "system", content = system } };

            foreach (var m in history.TakeLast(_opt.MaxHistoryTurns))
            {
                msgs.Add(new
                {
                    role = m.Role == ChatRole.User ? "user" : "assistant",
                    content = m.Content
                });
            }
            msgs.Add(new { role = "user", content = userMessage });

            string? text = provider switch
            {
                "ollama"             => await CallOllamaAsync(msgs, ct),
                "openai-compatible"  => await CallOpenAiCompatibleAsync(msgs, ct),
                _                    => null
            };

            if (string.IsNullOrWhiteSpace(text))
                return await _fallback.ReplyAsync(user, astro, userMessage, history, ct);

            return new ChatReplyVm
            {
                Reply = text!.Trim(),
                Intent = "llm",
                MoodEmoji = "🔮",
                At = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM call failed; using template fallback.");
            return await _fallback.ReplyAsync(user, astro, userMessage, history, ct);
        }
    }

    private static string BuildSystemPrompt(UserProfile u, AstroProfile a) =>
$@"You are 'AI Baba', a witty, kind, slightly cheeky Indian astrology guru who blends Vedic + Western astrology with humor.
Speak in short paragraphs (3-6 sentences). Use light Hinglish only when natural (e.g. 'beta', 'baba', 'ji'). No long lectures.
Always be uplifting, never harmful. Add one tiny emoji or two — never spam emojis.
You are not a doctor / lawyer / financial advisor — give vibes-based guidance, not medical/legal/financial advice.

USER PROFILE:
- Name: {u.Name}
- Birth date: {u.BirthDate:yyyy-MM-dd}
- Zodiac: {a.ZodiacSign} {a.ZodiacEmoji} ({a.Element}, ruled by {a.RulingPlanet}, {a.Modality})
- Chinese zodiac: {a.ChineseZodiac}
- Life path number: {a.LifePathNumber}
- Lucky color/day/number: {a.LuckyColor} / {a.LuckyDay} / {a.LuckyNumber}
- Soul vibe: {a.SoulVibe}

Your job: answer the user's question with astrological + numerological flavor, gentle humor, and one tiny actionable nudge.";

    private async Task<string?> CallOllamaAsync(List<object> messages, CancellationToken ct)
    {
        var url = $"{_opt.Endpoint.TrimEnd('/')}/api/chat";
        var body = new
        {
            model = _opt.Model,
            messages,
            stream = false,
            options = new { temperature = 0.85 }
        };

        using var resp = await _http.PostAsJsonAsync(url, body, ct);
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (doc.RootElement.TryGetProperty("message", out var m) &&
            m.TryGetProperty("content", out var c))
        {
            return c.GetString();
        }
        return null;
    }

    private async Task<string?> CallOpenAiCompatibleAsync(List<object> messages, CancellationToken ct)
    {
        var url = $"{_opt.Endpoint.TrimEnd('/')}/v1/chat/completions";
        var body = new
        {
            model = _opt.Model,
            messages,
            temperature = 0.85,
            max_tokens = 350
        };

        using var resp = await _http.PostAsJsonAsync(url, body, ct);
        resp.EnsureSuccessStatusCode();
        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
        {
            var first = choices[0];
            if (first.TryGetProperty("message", out var msg) &&
                msg.TryGetProperty("content", out var content))
            {
                return content.GetString();
            }
        }
        return null;
    }
}
