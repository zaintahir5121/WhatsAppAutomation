namespace AIBabaG.Web.ViewModels;

public class CosmicExperienceViewModel
{
    public string Name { get; set; } = "Cosmic Explorer";
    public string AvatarUrl { get; set; } = "/images/avatar-default.svg";
    public string Greeting { get; set; } = string.Empty;
    public string TodayEnergy { get; set; } = string.Empty;
    public string EnergyLine { get; set; } = string.Empty;
    public string SpiritAnimal { get; set; } = string.Empty;
    public string SpiritLine { get; set; } = string.Empty;
    public string ZodiacSign { get; set; } = string.Empty;
    public string HoroscopeSummary { get; set; } = string.Empty;
    public string LocationLabel { get; set; } = string.Empty;
    public bool CameraEnabled { get; set; }
    public bool IsGuest { get; set; }
    public string BirthDateDisplay { get; set; } = "Unknown";
    public List<FoodSuggestionViewModel> FoodSuggestions { get; set; } = new();
    public List<PlaceSuggestionViewModel> PlaceSuggestions { get; set; } = new();
    public List<LifeFlowMetricViewModel> LifeFlow { get; set; } = new();
    public List<FamousPersonalityViewModel> LivingPersonalities { get; set; } = new();
    public List<FamousPersonalityViewModel> HistoricalPersonalities { get; set; } = new();
    public List<ActivitySuggestionViewModel> Activities { get; set; } = new();
    public List<string> PrivacyTrustBullets { get; set; } = new();
}

public class FoodSuggestionViewModel
{
    public string Label { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string Emoji { get; set; } = string.Empty;
}

public class PlaceSuggestionViewModel
{
    public string Category { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}

public class LifeFlowMetricViewModel
{
    public string Area { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Gradient { get; set; } = string.Empty;
}

public class FamousPersonalityViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Story { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
    public string Connection { get; set; } = string.Empty;
}

public class ActivitySuggestionViewModel
{
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
}
