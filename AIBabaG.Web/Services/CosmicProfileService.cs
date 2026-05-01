using AIBabaG.Web.Data;
using AIBabaG.Web.Models;
using AIBabaG.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AIBabaG.Web.Services;

public class CosmicProfileService : ICosmicProfileService
{
    private readonly AppDbContext _db;
    private readonly ILocationService _locationService;
    private readonly IFamousPersonalityService _famousPersonalityService;
    private readonly IHuggingFaceService _huggingFaceService;

    private static readonly string[] MoodModes = { "calm", "hype", "focus", "chaos", "zen" };

    public CosmicProfileService(
        AppDbContext db,
        ILocationService locationService,
        IFamousPersonalityService famousPersonalityService,
        IHuggingFaceService huggingFaceService)
    {
        _db = db;
        _locationService = locationService;
        _famousPersonalityService = famousPersonalityService;
        _huggingFaceService = huggingFaceService;
    }

    public async Task<CosmicExperienceViewModel> BuildExperienceAsync(
        ClaimsPrincipal user,
        HttpContext httpContext,
        string? selectedMood,
        bool cameraEnabled,
        DateTime? dateOfBirthOverride,
        CancellationToken cancellationToken = default)
    {
        var email = user.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var name = user.FindFirstValue(ClaimTypes.Name) ?? "Cosmic Explorer";
        var externalId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.NewGuid().ToString("N");
        var avatarUrl = user.FindFirstValue("picture") ?? "/images/avatar-default.svg";
        var dobClaim = user.FindFirstValue("dob");
        var isGuest = user.HasClaim("auth_mode", "guest");

        DateTime? dob = dateOfBirthOverride;
        if (!dob.HasValue && DateTime.TryParse(dobClaim, out var parsedDob))
        {
            dob = parsedDob.Date;
        }
        else if (!dob.HasValue && isGuest)
        {
            dob = BuildDeterministicGuestDob(name);
        }

        var profile = await _db.UserProfiles.FirstOrDefaultAsync(x => x.ExternalId == externalId, cancellationToken);
        if (profile is null)
        {
            profile = new UserProfile
            {
                ExternalId = externalId,
                Email = string.IsNullOrWhiteSpace(email) ? $"guest-{externalId}@local" : email,
                Name = name,
                AvatarUrl = avatarUrl,
                DateOfBirth = dob
            };
            _db.UserProfiles.Add(profile);
            await _db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            profile.Name = name;
            profile.AvatarUrl = avatarUrl;
            if (dob.HasValue)
            {
                profile.DateOfBirth = dob;
            }
            await _db.SaveChangesAsync(cancellationToken);
        }

        var location = await _locationService.GetLocationAsync(httpContext, cancellationToken);
        var mood = BuildMood(selectedMood, name);
        var zodiac = ResolveZodiac(profile.DateOfBirth);
        var spiritAnimal = ResolveSpiritAnimal(zodiac, mood.Mode);
        var hfLine = await _huggingFaceService.GenerateCosmicLineAsync($"Create one short playful cosmic line for {name} who feels {mood.Mode}", cancellationToken);

        var (living, historical) = await _famousPersonalityService.BuildPersonalitiesAsync(zodiac, cancellationToken);

        var snapshot = new CosmicSnapshot
        {
            UserProfileId = profile.Id,
            EnergyMode = mood.Mode,
            EnergyLine = mood.Punchline,
            SpiritAnimal = spiritAnimal,
            SpiritLine = hfLine,
            LocationCity = location.City,
            LocationCountry = location.Country,
            HoroscopeSummary = $"{zodiac} season says: trust your rhythm and make one bold move."
        };

        _db.CosmicSnapshots.Add(snapshot);
        await _db.SaveChangesAsync(cancellationToken);

        return new CosmicExperienceViewModel
        {
            Name = profile.Name,
            AvatarUrl = profile.AvatarUrl ?? "/images/avatar-default.svg",
            Greeting = $"Hey {profile.Name} 👋 Welcome to Your AI-Cosmic Space",
            TodayEnergy = mood.Mode,
            EnergyLine = mood.Punchline,
            SpiritAnimal = spiritAnimal,
            SpiritLine = hfLine,
            ZodiacSign = zodiac,
            HoroscopeSummary = snapshot.HoroscopeSummary,
            LocationLabel = $"{location.City}, {location.Country}",
            CameraEnabled = cameraEnabled,
            IsGuest = isGuest,
            BirthDateDisplay = profile.DateOfBirth?.ToString("dd MMM yyyy") ?? "Unknown",
            FoodSuggestions = BuildFoods(mood.Mode),
            PlaceSuggestions = BuildPlaces(location),
            LifeFlow = BuildLifeFlow(name, zodiac),
            LivingPersonalities = living,
            HistoricalPersonalities = historical,
            Activities = BuildActivities(mood.Mode),
            PrivacyTrustBullets = new List<string>
            {
                "No spam",
                "No images stored",
                "AI-powered, privacy-first",
                "Your data stays yours"
            }
        };
    }

    private static DateTime BuildDeterministicGuestDob(string name)
    {
        var hash = Math.Abs(name.GetHashCode());
        var year = 1990 + (hash % 14);
        var month = 1 + (hash % 12);
        var day = 1 + (hash % 28);
        return new DateTime(year, month, day);
    }

    private static MoodInsight BuildMood(string? selectedMood, string seed)
    {
        var mood = selectedMood?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(mood))
        {
            mood = MoodModes[Math.Abs(seed.GetHashCode()) % MoodModes.Length];
        }

        return mood switch
        {
            "calm" => new MoodInsight("Calm Ocean", "You are peaceful today - dangerous tomorrow.", "#6EE7F9"),
            "hype" => new MoodInsight("Solar Spark", "Main character energy detected. Handle with style.", "#FDBA74"),
            "focus" => new MoodInsight("Midnight Focus", "Quiet mind, loud results.", "#A78BFA"),
            "chaos" => new MoodInsight("Playful Chaos", "Your luck likes movement today.", "#F472B6"),
            _ => new MoodInsight("Zen Warrior", "Soft smile, unstoppable core.", "#34D399")
        };
    }

    private static string ResolveZodiac(DateTime? dateOfBirth)
    {
        if (!dateOfBirth.HasValue)
        {
            return "Leo";
        }

        var m = dateOfBirth.Value.Month;
        var d = dateOfBirth.Value.Day;

        return (m, d) switch
        {
            (3, >= 21) or (4, <= 19) => "Aries",
            (4, >= 20) or (5, <= 20) => "Taurus",
            (5, >= 21) or (6, <= 20) => "Gemini",
            (6, >= 21) or (7, <= 22) => "Cancer",
            (7, >= 23) or (8, <= 22) => "Leo",
            (8, >= 23) or (9, <= 22) => "Virgo",
            (9, >= 23) or (10, <= 22) => "Libra",
            (10, >= 23) or (11, <= 21) => "Scorpio",
            (11, >= 22) or (12, <= 21) => "Sagittarius",
            (12, >= 22) or (1, <= 19) => "Capricorn",
            (1, >= 20) or (2, <= 18) => "Aquarius",
            _ => "Pisces"
        };
    }

    private static string ResolveSpiritAnimal(string zodiac, string mood)
    {
        var map = new Dictionary<string, string>
        {
            ["Aries"] = "Tiger",
            ["Taurus"] = "Bear",
            ["Gemini"] = "Fox",
            ["Cancer"] = "Dolphin",
            ["Leo"] = "Lion",
            ["Virgo"] = "Owl",
            ["Libra"] = "Swan",
            ["Scorpio"] = "Wolf",
            ["Sagittarius"] = "Horse",
            ["Capricorn"] = "Mountain Goat",
            ["Aquarius"] = "Hawk",
            ["Pisces"] = "Whale"
        };

        if (!map.TryGetValue(zodiac, out var animal))
        {
            animal = "Phoenix";
        }

        if (mood.Contains("Chaos", StringComparison.OrdinalIgnoreCase))
        {
            return "Phoenix";
        }

        return animal;
    }

    private static List<FoodSuggestionViewModel> BuildFoods(string mode)
    {
        var grounding = "https://images.unsplash.com/photo-1547592166-23ac45744acd?auto=format&fit=crop&w=900&q=80";
        var energy = "https://images.unsplash.com/photo-1498837167922-ddd27525d352?auto=format&fit=crop&w=900&q=80";
        var comfort = "https://images.unsplash.com/photo-1565299624946-b28f40a0ae38?auto=format&fit=crop&w=900&q=80";

        return new List<FoodSuggestionViewModel>
        {
            new() { Label = "Grounding foods", Emoji = "🥑", ImageUrl = grounding },
            new() { Label = mode.Contains("Spark") ? "High-energy foods" : "Balanced-energy foods", Emoji = "⚡", ImageUrl = energy },
            new() { Label = "Comfort foods", Emoji = "🍜", ImageUrl = comfort }
        };
    }

    private static List<PlaceSuggestionViewModel> BuildPlaces(LocationInsight location)
    {
        var city = string.IsNullOrWhiteSpace(location.City) || location.City.Contains("Unknown") ? "your city" : location.City;
        return new List<PlaceSuggestionViewModel>
        {
            new() { Category = "Nature", Name = $"Sunrise Park near {city}", Icon = "🌿", ImageUrl = "https://images.unsplash.com/photo-1501785888041-af3ef285b470?auto=format&fit=crop&w=900&q=80" },
            new() { Category = "Cafe", Name = $"Moonbrew Cafe, {city}", Icon = "☕", ImageUrl = "https://images.unsplash.com/photo-1495474472287-4d71bcdd2085?auto=format&fit=crop&w=900&q=80" },
            new() { Category = "Spiritual", Name = "Crystal Circle Studio", Icon = "🕯️", ImageUrl = "https://images.unsplash.com/photo-1513694203232-719a280e022f?auto=format&fit=crop&w=900&q=80" },
            new() { Category = "Travel", Name = "Weekend escape inspiration", Icon = "🧭", ImageUrl = "https://images.unsplash.com/photo-1488646953014-85cb44e25828?auto=format&fit=crop&w=900&q=80" }
        };
    }

    private static List<LifeFlowMetricViewModel> BuildLifeFlow(string seed, string zodiac)
    {
        var areas = new[]
        {
            ("Leadership", "👑", "linear-gradient(135deg,#7C3AED,#A78BFA)"),
            ("Growth", "🌱", "linear-gradient(135deg,#059669,#34D399)"),
            ("Career", "🚀", "linear-gradient(135deg,#2563EB,#60A5FA)"),
            ("Knowledge", "📚", "linear-gradient(135deg,#0EA5E9,#67E8F9)"),
            ("Mind & Body", "🧘", "linear-gradient(135deg,#DB2777,#F472B6)"),
            ("Relationships", "💞", "linear-gradient(135deg,#EA580C,#FB923C)"),
            ("Inspiration", "✨", "linear-gradient(135deg,#9333EA,#C084FC)"),
            ("Lucky Elements", "🍀", "linear-gradient(135deg,#16A34A,#86EFAC)")
        };

        var hash = Math.Abs($"{seed}-{zodiac}".GetHashCode());
        var list = new List<LifeFlowMetricViewModel>();

        for (var i = 0; i < areas.Length; i++)
        {
            var score = 58 + ((hash + i * 13) % 42);
            list.Add(new LifeFlowMetricViewModel
            {
                Area = areas[i].Item1,
                Icon = areas[i].Item2,
                Score = score,
                Gradient = areas[i].Item3
            });
        }

        return list;
    }

    private static List<ActivitySuggestionViewModel> BuildActivities(string mode)
    {
        var lower = mode.ToLowerInvariant();

        if (lower.Contains("calm") || lower.Contains("zen"))
        {
            return new List<ActivitySuggestionViewModel>
            {
                new() { Type = "Exercise", Title = "10-min moonwalk stretch", Icon = "🧎", Action = "Open gentle routine" },
                new() { Type = "Breathing", Title = "4-7-8 cosmic breath", Icon = "🌬️", Action = "Start breath timer" },
                new() { Type = "Game", Title = "Constellation puzzle", Icon = "🧩", Action = "Play now" }
            };
        }

        if (lower.Contains("spark") || lower.Contains("chaos"))
        {
            return new List<ActivitySuggestionViewModel>
            {
                new() { Type = "Exercise", Title = "3-song dance burst", Icon = "💃", Action = "Start playlist" },
                new() { Type = "Game", Title = "30-sec reflex challenge", Icon = "🎮", Action = "Try challenge" },
                new() { Type = "Breathing", Title = "Rocket inhale/exhale", Icon = "🚀", Action = "Begin" }
            };
        }

        return new List<ActivitySuggestionViewModel>
        {
            new() { Type = "Exercise", Title = "Power walk + affirmation", Icon = "🚶", Action = "Track walk" },
            new() { Type = "Game", Title = "Word orbit mini-game", Icon = "🪐", Action = "Play" },
            new() { Type = "Breathing", Title = "Square breathing", Icon = "🫁", Action = "Start" }
        };
    }
}
