using AiBabaG.Models;

namespace AiBabaG.Services;

public interface IAstroEngine
{
    AstroProfile Build(DateTime birthDate);
}

public class AstroEngine : IAstroEngine
{
    private static readonly (int m, int d, string sign, string emoji, string element, string planet, string modality)[] Zodiac =
    {
        (3, 21, "Aries",       "♈", "Fire",  "Mars",    "Cardinal"),
        (4, 20, "Taurus",      "♉", "Earth", "Venus",   "Fixed"),
        (5, 21, "Gemini",      "♊", "Air",   "Mercury", "Mutable"),
        (6, 21, "Cancer",      "♋", "Water", "Moon",    "Cardinal"),
        (7, 23, "Leo",         "♌", "Fire",  "Sun",     "Fixed"),
        (8, 23, "Virgo",       "♍", "Earth", "Mercury", "Mutable"),
        (9, 23, "Libra",       "♎", "Air",   "Venus",   "Cardinal"),
        (10,23, "Scorpio",     "♏", "Water", "Pluto",   "Fixed"),
        (11,22, "Sagittarius", "♐", "Fire",  "Jupiter", "Mutable"),
        (12,22, "Capricorn",   "♑", "Earth", "Saturn",  "Cardinal"),
        (1, 20, "Aquarius",    "♒", "Air",   "Uranus",  "Fixed"),
        (2, 19, "Pisces",      "♓", "Water", "Neptune", "Mutable"),
    };

    private static readonly string[] ChineseAnimals =
    {
        "Monkey","Rooster","Dog","Pig","Rat","Ox",
        "Tiger","Rabbit","Dragon","Snake","Horse","Goat"
    };

    private static readonly Dictionary<string, (string color, string day, int number, string vibe)> SignFlavor = new()
    {
        ["Aries"]       = ("Red",       "Tuesday",   9, "Spicy main-character energy 🔥"),
        ["Taurus"]      = ("Green",     "Friday",    6, "Comfort-loving foodie soul 🥐"),
        ["Gemini"]      = ("Yellow",    "Wednesday", 5, "Two browsers, 47 tabs open 🧠"),
        ["Cancer"]      = ("Silver",    "Monday",    2, "Soft outside, softer inside 🌙"),
        ["Leo"]         = ("Gold",      "Sunday",    1, "Walking spotlight ✨"),
        ["Virgo"]       = ("Navy",      "Wednesday", 5, "Spreadsheet for feelings 📊"),
        ["Libra"]       = ("Pink",      "Friday",    6, "Vibe curator, peace-keeper 🕊️"),
        ["Scorpio"]     = ("Maroon",    "Tuesday",   8, "Detective of every group chat 🕵️"),
        ["Sagittarius"] = ("Purple",    "Thursday",  3, "Suitcase always half-packed 🌍"),
        ["Capricorn"]   = ("Charcoal",  "Saturday",  8, "Born tired, grinding anyway 💼"),
        ["Aquarius"]    = ("Electric Blue","Saturday",4, "Future-brain, weird in the best way 🛸"),
        ["Pisces"]      = ("Sea Green", "Thursday",  7, "Daydreaming through reality 🐚"),
    };

    public AstroProfile Build(DateTime birthDate)
    {
        var (sign, emoji, element, planet, modality) = GetZodiac(birthDate);
        var flavor = SignFlavor[sign];

        var dob = birthDate.Date;
        var today = DateTime.UtcNow.Date;
        var days = Math.Max(0, (int)(today - dob).TotalDays);
        var age = AgeFrom(dob, today);

        return new AstroProfile
        {
            ZodiacSign = sign,
            ZodiacEmoji = emoji,
            Element = element,
            RulingPlanet = planet,
            Modality = modality,
            ChineseZodiac = GetChineseZodiac(dob.Year),
            LifePathNumber = LifePath(dob),
            LuckyColor = flavor.color,
            LuckyDay = flavor.day,
            LuckyNumber = flavor.number,
            SoulVibe = flavor.vibe,
            AgeYears = age,
            DaysAlive = days,
            HeartbeatsApprox = (int)Math.Min(int.MaxValue, days * 24L * 60L * 72L / 1000L) // in thousands
        };
    }

    private static (string sign, string emoji, string element, string planet, string modality) GetZodiac(DateTime d)
    {
        var m = d.Month;
        var day = d.Day;

        // Find latest entry whose start (m,d) is <= birth (m,d), with December-Capricorn wrap.
        // Sort table doesn't help with wrap — handle explicitly.
        // Capricorn: Dec 22 - Jan 19
        if ((m == 12 && day >= 22) || (m == 1 && day <= 19))
            return Tuple("Capricorn");
        if (m == 1 || (m == 2 && day <= 18))
            return Tuple("Aquarius");
        if ((m == 2 && day >= 19) || (m == 3 && day <= 20))
            return Tuple("Pisces");
        if ((m == 3 && day >= 21) || (m == 4 && day <= 19))
            return Tuple("Aries");
        if ((m == 4 && day >= 20) || (m == 5 && day <= 20))
            return Tuple("Taurus");
        if ((m == 5 && day >= 21) || (m == 6 && day <= 20))
            return Tuple("Gemini");
        if ((m == 6 && day >= 21) || (m == 7 && day <= 22))
            return Tuple("Cancer");
        if ((m == 7 && day >= 23) || (m == 8 && day <= 22))
            return Tuple("Leo");
        if ((m == 8 && day >= 23) || (m == 9 && day <= 22))
            return Tuple("Virgo");
        if ((m == 9 && day >= 23) || (m == 10 && day <= 22))
            return Tuple("Libra");
        if ((m == 10 && day >= 23) || (m == 11 && day <= 21))
            return Tuple("Scorpio");
        return Tuple("Sagittarius");

        static (string, string, string, string, string) Tuple(string name) => name switch
        {
            "Aries"       => ("Aries",       "♈", "Fire",  "Mars",    "Cardinal"),
            "Taurus"      => ("Taurus",      "♉", "Earth", "Venus",   "Fixed"),
            "Gemini"      => ("Gemini",      "♊", "Air",   "Mercury", "Mutable"),
            "Cancer"      => ("Cancer",      "♋", "Water", "Moon",    "Cardinal"),
            "Leo"         => ("Leo",         "♌", "Fire",  "Sun",     "Fixed"),
            "Virgo"       => ("Virgo",       "♍", "Earth", "Mercury", "Mutable"),
            "Libra"       => ("Libra",       "♎", "Air",   "Venus",   "Cardinal"),
            "Scorpio"     => ("Scorpio",     "♏", "Water", "Pluto",   "Fixed"),
            "Sagittarius" => ("Sagittarius", "♐", "Fire",  "Jupiter", "Mutable"),
            "Capricorn"   => ("Capricorn",   "♑", "Earth", "Saturn",  "Cardinal"),
            "Aquarius"    => ("Aquarius",    "♒", "Air",   "Uranus",  "Fixed"),
            _             => ("Pisces",      "♓", "Water", "Neptune", "Mutable"),
        };
    }

    private static string GetChineseZodiac(int year)
    {
        // 1900 = Rat. Use modulo 12.
        var idx = ((year - 1900) % 12 + 12) % 12;
        var animals = new[] { "Rat","Ox","Tiger","Rabbit","Dragon","Snake","Horse","Goat","Monkey","Rooster","Dog","Pig" };
        return animals[idx];
    }

    private static int LifePath(DateTime d)
    {
        var sum = SumDigits(d.Year) + SumDigits(d.Month) + SumDigits(d.Day);
        while (sum > 9 && sum != 11 && sum != 22 && sum != 33)
            sum = SumDigits(sum);
        return sum;
    }

    private static int SumDigits(int n)
    {
        n = Math.Abs(n);
        var s = 0;
        while (n > 0) { s += n % 10; n /= 10; }
        return s;
    }

    private static int AgeFrom(DateTime dob, DateTime today)
    {
        var a = today.Year - dob.Year;
        if (today < dob.AddYears(a)) a--;
        return Math.Max(0, a);
    }
}
