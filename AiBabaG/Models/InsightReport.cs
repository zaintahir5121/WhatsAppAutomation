namespace AiBabaG.Models;

public class InsightReport
{
    public AstroProfile Astro { get; set; } = new();

    public DomainInsight Career { get; set; } = new();
    public DomainInsight Health { get; set; } = new();
    public DomainInsight Wealth { get; set; } = new();
    public DomainInsight Education { get; set; } = new();
    public DomainInsight Relationships { get; set; } = new();
    public DomainInsight Growth { get; set; } = new();
    public DomainInsight Travel { get; set; } = new();
    public DomainInsight Family { get; set; } = new();

    public string DailyRoast { get; set; } = string.Empty;
    public string DailyAdvice { get; set; } = string.Empty;
    public string DailyMantra { get; set; } = string.Empty;

    public List<FamousPerson> FamousTwins { get; set; } = new();
    public List<string> FunFacts { get; set; } = new();
}

public class DomainInsight
{
    public string Domain { get; set; } = string.Empty;
    public string Emoji { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Headline { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string FutureForecast { get; set; } = string.Empty;
    public string FunnyTip { get; set; } = string.Empty;
}
