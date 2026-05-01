using System.ComponentModel.DataAnnotations;

namespace AiBabaG.Models;

public class CrystalBallInputVm
{
    [Required(ErrorMessage = "Tell Baba your name na 🙏")]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Stars need your birthday")]
    [DataType(DataType.Date)]
    public DateTime BirthDate { get; set; } = new DateTime(2000, 1, 1);

    [DataType(DataType.Time)]
    public TimeSpan? BirthTime { get; set; }

    [StringLength(80)]
    public string? BirthPlace { get; set; }

    [StringLength(10)]
    public string? Gender { get; set; }
}

public class ChatInputVm
{
    public int UserProfileId { get; set; }

    [Required]
    [StringLength(500)]
    public string Message { get; set; } = string.Empty;
}

public class ChatReplyVm
{
    public string Reply { get; set; } = string.Empty;
    public string Intent { get; set; } = string.Empty;
    public string MoodEmoji { get; set; } = "🔮";
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class DashboardVm
{
    public UserProfile User { get; set; } = new();
    public InsightReport Report { get; set; } = new();
    public List<ChatMessage> RecentMessages { get; set; } = new();
}
