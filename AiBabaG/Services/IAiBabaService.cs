using AiBabaG.Models;

namespace AiBabaG.Services;

public interface IAiBabaService
{
    Task<ChatReplyVm> ReplyAsync(UserProfile user, AstroProfile astro, string userMessage,
        IReadOnlyList<ChatMessage> history, CancellationToken ct = default);
}
