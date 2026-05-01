using AiBabaG.Data;
using AiBabaG.Models;
using AiBabaG.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiBabaG.Controllers;

[Route("[controller]")]
public class ChatController : Controller
{
    private const int MaxHistoryFetched = 16;

    private readonly AppDbContext _db;
    private readonly IAstroEngine _astro;
    private readonly IAiBabaService _baba;
    private readonly ILogger<ChatController> _logger;

    public ChatController(AppDbContext db, IAstroEngine astro, IAiBabaService baba, ILogger<ChatController> logger)
    {
        _db = db;
        _astro = astro;
        _baba = baba;
        _logger = logger;
    }

    [HttpPost("send")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send([FromForm] ChatInputVm input, CancellationToken ct)
    {
        if (input is null || string.IsNullOrWhiteSpace(input.Message))
            return BadRequest(new { error = "Message cannot be empty." });

        var user = await _db.UserProfiles.FirstOrDefaultAsync(u => u.Id == input.UserProfileId, ct);
        if (user is null) return NotFound(new { error = "User not found." });

        if (input.Message.Length > 500)
            input.Message = input.Message[..500];

        var astro = _astro.Build(user.BirthDate);

        var history = await _db.ChatMessages
            .Where(m => m.UserProfileId == user.Id)
            .OrderByDescending(m => m.CreatedAt)
            .Take(MaxHistoryFetched)
            .ToListAsync(ct);
        history.Reverse();

        var userMsg = new ChatMessage
        {
            UserProfileId = user.Id,
            Role = ChatRole.User,
            Content = input.Message.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.ChatMessages.Add(userMsg);

        ChatReplyVm reply;
        try
        {
            reply = await _baba.ReplyAsync(user, astro, input.Message, history, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Baba reply failed");
            reply = new ChatReplyVm
            {
                Reply = "🪔 Baba's connection to the cosmos is buffering. Try again in a moment.",
                Intent = "error",
                MoodEmoji = "🪔"
            };
        }

        var babaMsg = new ChatMessage
        {
            UserProfileId = user.Id,
            Role = ChatRole.Baba,
            Content = reply.Reply,
            Intent = reply.Intent,
            CreatedAt = DateTime.UtcNow
        };
        _db.ChatMessages.Add(babaMsg);

        user.TotalChats += 1;
        await _db.SaveChangesAsync(ct);

        return Json(new
        {
            reply = reply.Reply,
            intent = reply.Intent,
            emoji = reply.MoodEmoji,
            at = reply.At,
            totalChats = user.TotalChats
        });
    }

    [HttpGet("history/{userId:int}")]
    public async Task<IActionResult> History(int userId, CancellationToken ct)
    {
        var msgs = await _db.ChatMessages
            .Where(m => m.UserProfileId == userId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new { role = m.Role.ToString(), content = m.Content, at = m.CreatedAt })
            .ToListAsync(ct);

        return Json(msgs);
    }
}
