using System.Net.Http.Headers;
using AIBabaG.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AIBabaG.Web.Controllers;

[ApiController]
[Route("api/mood")]
public class MoodApiController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApiOptions _apiOptions;

    public MoodApiController(IHttpClientFactory httpClientFactory, IOptions<ApiOptions> apiOptions)
    {
        _httpClientFactory = httpClientFactory;
        _apiOptions = apiOptions.Value;
    }

    public sealed class MoodAnalyzeRequest
    {
        public string? Base64Image { get; set; }
    }

    [Authorize]
    [HttpPost("analyze")]
    public async Task<IActionResult> Analyze([FromBody] MoodAnalyzeRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Base64Image))
        {
            return BadRequest(new { mood = "focus", reason = "No image provided" });
        }

        if (string.IsNullOrWhiteSpace(_apiOptions.HuggingFace.ApiKey))
        {
            return Ok(new { mood = GuessMoodWithoutApi(), reason = "HF key missing, fallback mode" });
        }

        try
        {
            var bytes = Convert.FromBase64String(request.Base64Image.Split(',').Last());
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiOptions.HuggingFace.ApiKey);

            using var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            using var response = await client.PostAsync(_apiOptions.Yolo.Endpoint, content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            var mood = InferMoodFromDetections(text);
            return Ok(new { mood, reason = "inferred from optional camera vibe" });
        }
        catch
        {
            return Ok(new { mood = GuessMoodWithoutApi(), reason = "camera analysis fallback" });
        }
    }

    private static string InferMoodFromDetections(string responseText)
    {
        var payload = responseText.ToLowerInvariant();
        if (payload.Contains("smile") || payload.Contains("person")) return "hype";
        if (payload.Contains("book") || payload.Contains("laptop")) return "focus";
        if (payload.Contains("cat") || payload.Contains("dog")) return "calm";
        return GuessMoodWithoutApi();
    }

    private static string GuessMoodWithoutApi()
    {
        var moods = new[] { "calm", "hype", "focus", "chaos" };
        var seed = Math.Abs(DateTime.UtcNow.Minute.GetHashCode() ^ Environment.TickCount);
        return moods[seed % moods.Length];
    }
}
