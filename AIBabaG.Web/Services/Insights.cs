namespace AIBabaG.Web.Services;

public record LocationInsight(string City, string Country, string Region, double Latitude, double Longitude);
public record MoodInsight(string Mode, string Punchline, string ColorToken);
