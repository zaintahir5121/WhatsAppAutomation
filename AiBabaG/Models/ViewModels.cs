using System.ComponentModel.DataAnnotations;

namespace AiBabaG.Models;

public class BirthdayInputVm
{
    [Required(ErrorMessage = "Stars need your birthday")]
    [DataType(DataType.Date)]
    public DateTime BirthDate { get; set; } = new DateTime(1995, 1, 1);

    [DataType(DataType.Time)]
    public TimeSpan? BirthTime { get; set; }

    [StringLength(80)]
    public string? BirthPlace { get; set; }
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
    public string ReadingSource { get; set; } = "template";
}
