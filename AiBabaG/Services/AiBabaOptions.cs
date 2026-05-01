namespace AiBabaG.Services;

public class AiBabaOptions
{
    /// <summary>"template" (offline) or "ollama" or "openai-compatible".</summary>
    public string Provider { get; set; } = "template";

    /// <summary>Base URL for OpenAI-compatible / Ollama endpoint.</summary>
    public string Endpoint { get; set; } = "http://localhost:11434";

    /// <summary>Model name for the LLM provider (e.g. "llama3.1", "mistral", "phi3").</summary>
    public string Model { get; set; } = "llama3.1";

    /// <summary>Optional API key (HuggingFace / OpenAI-compatible).</summary>
    public string? ApiKey { get; set; }

    public int MaxHistoryTurns { get; set; } = 8;

    public int TimeoutSeconds { get; set; } = 25;
}
