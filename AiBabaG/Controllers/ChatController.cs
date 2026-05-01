using AiBabaG.Data;
using AiBabaG.Models;
using AiBabaG.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiBabaG.Controllers;

[Authorize]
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

    public class SendDto
    {
        public string Message { get; set; } = string.Empty;
    }

    [HttpPost("send")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send([FromForm] SendDto input, CancellationToken ct)
    {
        var userId = User.GetAiBabaUserId();
        if (userId is null) return Unauthorized();

        if (input is null || string.IsNullOrWhiteSpace(input.Message))
            return BadRequest(new { error = "Message cannot be empty." });

        var user = await _db.UserProfiles.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || user.BirthDate is null) return BadRequest(new { error = "Birthday missing." });

        var msgText = input.Message.Length > 500 ? input.Message[..500] : input.Message.Trim();

        var astro = _astro.Build(user.BirthDate.Value);

        var history = await _db.ChatMessages
            .Where(m => m.UserProfileId == user.Id)
            .OrderByDescending(m => m.CreatedAt)
            .Take(MaxHistoryFetched)
            .ToListAsync(ct);
        history.Reverse();

        _db.ChatMessages.Add(new ChatMessage
        {
            UserProfileId = user.Id,
            Role = ChatRole.User,
            Content = msgText,
            CreatedAt = DateTime.UtcNow
        });

        ChatReplyVm reply;
        try
        {
            reply = await _baba.ReplyAsync(user, astro, msgText, history, ct);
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

        _db.ChatMessages.Add(new ChatMessage
        {
            UserProfileId = user.Id,
            Role = ChatRole.Baba,
            Content = reply.Reply,
            Intent = reply.Intent,
            CreatedAt = DateTime.UtcNow
        });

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

    [HttpGet("history")]
    public async Task<IActionResult> History(CancellationToken ct)
    {
        var userId = User.GetAiBabaUserId();
        if (userId is null) return Unauthorized();

        var msgs = await _db.ChatMessages
            .Where(m => m.UserProfileId == userId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new { role = m.Role.ToString(), content = m.Content, at = m.CreatedAt })
            .ToListAsync(ct);

        return Json(msgs);
    }
}
