using AiBabaG.Models;

namespace AiBabaG.Services;

public interface IInsightEngine
{
    InsightReport Build(UserProfile user, AstroProfile astro, IReadOnlyList<FamousPerson> twins);
}

public class InsightEngine : IInsightEngine
{
    // Deterministic-but-fun: same user + same day => same report (good for SQLite caching feel)
    public InsightReport Build(UserProfile user, AstroProfile astro, IReadOnlyList<FamousPerson> twins)
    {
        var seed = StableSeed(user.BirthDate, DateTime.UtcNow.Date, user.Name);
        var rng = new Random(seed);

        var report = new InsightReport
        {
            Astro = astro,
            FamousTwins = twins.Take(8).ToList(),
            Career = BuildCareer(astro, rng),
            Health = BuildHealth(astro, rng),
            Wealth = BuildWealth(astro, rng),
            Education = BuildEducation(astro, rng),
            Relationships = BuildRelationships(astro, rng),
            Growth = BuildGrowth(astro, rng),
            Travel = BuildTravel(astro, rng),
            Family = BuildFamily(astro, rng),
            DailyRoast = Pick(rng, RoastsFor(astro)),
            DailyAdvice = Pick(rng, AdviceFor(astro)),
            DailyMantra = Pick(rng, Mantras),
            FunFacts = BuildFunFacts(astro, user)
        };

        return report;
    }

    private static int StableSeed(DateTime dob, DateTime today, string name)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + dob.GetHashCode();
            h = h * 31 + today.GetHashCode();
            h = h * 31 + (name ?? "").ToLowerInvariant().GetHashCode();
            return h;
        }
    }

    private static T Pick<T>(Random r, IReadOnlyList<T> list) => list[r.Next(list.Count)];

    private static int Score(Random r, int min, int max) => r.Next(min, max + 1);

    private DomainInsight BuildCareer(AstroProfile a, Random r) => new()
    {
        Domain = "Career",
        Emoji = "💼",
        Score = Score(r, 60, 95),
        Headline = $"{a.RulingPlanet} is hyping up your career chart this season.",
        Detail = a.Element switch
        {
            "Fire"  => "You lead from the front. Promotions love you, but boredom is your kryptonite.",
            "Earth" => "Slow, steady, structured — you build empires, not hype reels.",
            "Air"   => "Networking is your superpower. Your DMs are basically a job board.",
            _       => "Creative roles where empathy is currency — design, content, healing, art."
        },
        FutureForecast = Pick(r, new[]
        {
            "Next 90 days: a senior somewhere notices your work. Be slightly extra in meetings.",
            "Big role-shift incoming around your next birthday — say yes faster than you usually do.",
            "A side project will pay better than your job in 18 months. Don't ignore it.",
            "Mercury is whispering: update LinkedIn this week, opportunity is sniffing around."
        }),
        FunnyTip = "Dress one notch nicer than your laziness wants. Stars notice."
    };

    private DomainInsight BuildHealth(AstroProfile a, Random r) => new()
    {
        Domain = "Health",
        Emoji = "🧘",
        Score = Score(r, 55, 92),
        Headline = $"{a.ZodiacSign} body type → {(a.Element == "Fire" ? "high voltage" : a.Element == "Water" ? "emotional" : a.Element == "Earth" ? "sturdy" : "restless")} system.",
        Detail = a.Element switch
        {
            "Fire"  => "Adrenaline runs you. Watch acidity, sleep, and overtraining.",
            "Earth" => "Strong stamina, but the neck/back complain when you over-sit.",
            "Air"   => "Mind faster than body. Breathwork > caffeine. Trust me.",
            _       => "Hydration and feet care matter more than you think. Soft body, deep emotions."
        },
        FutureForecast = Pick(r, new[]
        {
            "Next quarter, energy peaks if you actually sleep before midnight 3 nights a week.",
            "A small habit (10-min walk after meals) compounds into a glow-up by next year.",
            "Mid-year, listen to your gut — literally. Digestion is your weather forecast.",
            "Stress sneaks in via shoulders. Stretch like you mean it."
        }),
        FunnyTip = "Water > everything. Yes, even chai. (Almost.)"
    };

    private DomainInsight BuildWealth(AstroProfile a, Random r) => new()
    {
        Domain = "Wealth",
        Emoji = "💰",
        Score = Score(r, 50, 95),
        Headline = $"Lakshmi-Saturn combo for {a.ZodiacSign} = patient money, not lottery money.",
        Detail = a.LifePathNumber switch
        {
            1 => "Born to lead income streams. Solo ventures > salaried life eventually.",
            2 => "Money flows through partnerships. Choose collaborators carefully.",
            3 => "Creative income, content, communication — your wallet loves words.",
            4 => "Stable, structured, real-estate vibes. Boring builds wealth.",
            5 => "Multiple streams or you'll get bored and broke. Diversify.",
            6 => "Family / home / care economy = your money zone.",
            7 => "Research, niche expertise, or spiritual work pays unexpectedly well.",
            8 => "Big money karma — if you respect it, it respects you back.",
            9 => "You earn well, but giving back is literally written in your numbers.",
            _ => "Master number — your money story is a movie, not a sentence."
        },
        FutureForecast = Pick(r, new[]
        {
            "An unexpected income source opens within 6-9 months. Don't insult small beginnings.",
            "Avoid one big lifestyle upgrade this year — that money is meant to multiply, not flex.",
            "Investing systematically beats one 'genius' bet. Saturn likes SIPs.",
            "A bonus or repayment surprises you near a Full Moon."
        }),
        FunnyTip = "Stop checking the stock app every 4 minutes. Stars said so. 📵"
    };

    private DomainInsight BuildEducation(AstroProfile a, Random r) => new()
    {
        Domain = "Education",
        Emoji = "📚",
        Score = Score(r, 60, 95),
        Headline = $"{a.RulingPlanet}'s student vibe: {(a.Element == "Air" ? "fast learner, weak finisher" : a.Element == "Earth" ? "slow learner, strong finisher" : a.Element == "Fire" ? "burst learner — sprints, not marathons" : "intuitive learner — vibes-first, syllabus second")}.",
        Detail = "You learn best when there's a story or a stake. Pure rote is your enemy. Find a teacher who entertains and your IQ goes up 20 points instantly.",
        FutureForecast = Pick(r, new[]
        {
            "A course / certification you start this year pays back hard in 2 years.",
            "Mentorship arrives in disguise — possibly someone younger than you.",
            "An old book or topic re-enters your life and finally clicks.",
            "Skill stacking > degree stacking for your chart."
        }),
        FunnyTip = "Read 10 pages a day. Saturn checks. 📖"
    };

    private DomainInsight BuildRelationships(AstroProfile a, Random r) => new()
    {
        Domain = "Relationships",
        Emoji = "💞",
        Score = Score(r, 50, 95),
        Headline = $"Venus says {a.ZodiacSign} loves like a {(a.Element == "Fire" ? "fireworks show" : a.Element == "Water" ? "tide" : a.Element == "Earth" ? "fortress" : "playlist")}.",
        Detail = a.Element switch
        {
            "Fire"  => "Intense, fast, sometimes impatient. Your love language is energy.",
            "Earth" => "Loyal to the bone. Slow to start, hard to lose.",
            "Air"   => "You fall in love with conversations more than faces. Talk is foreplay.",
            _       => "Empath in love. Boundaries are your homework, romance is your nature."
        },
        FutureForecast = Pick(r, new[]
        {
            "Someone from your past re-enters around the next eclipse. Decide consciously.",
            "A meaningful connection sparks in a non-romantic setting (work, hobby, travel).",
            "If single — a Water/Earth sign is your peace, a Fire/Air sign is your chaos.",
            "Your friendships level up this year. Some friends become chosen family."
        }),
        FunnyTip = "Reply to that one text you've been ignoring. Yes, that one. 👀"
    };

    private DomainInsight BuildGrowth(AstroProfile a, Random r) => new()
    {
        Domain = "Personal Growth",
        Emoji = "🌱",
        Score = Score(r, 65, 96),
        Headline = $"Life Path {a.LifePathNumber} = your soul came here to learn {GrowthLesson(a.LifePathNumber)}.",
        Detail = "You grow fastest when slightly uncomfortable. Comfort is sweet but it doesn't sculpt anything.",
        FutureForecast = Pick(r, new[]
        {
            "A 'small' decision this month changes the next 5 years. Don't autopilot.",
            "An identity-shift is brewing — what you defended at 22 won't define you at 32.",
            "Saturn return / mid-life cycle is friendlier than people scared you about.",
            "Therapy / journaling / a long walk weekly is non-negotiable for your chart."
        }),
        FunnyTip = "Touch grass, baba says. 🌿"
    };

    private DomainInsight BuildTravel(AstroProfile a, Random r) => new()
    {
        Domain = "Travel",
        Emoji = "✈️",
        Score = Score(r, 55, 95),
        Headline = $"{a.ZodiacSign} + {a.ChineseZodiac} = passport always one stamp away from happiness.",
        Detail = "You don't travel to see places — you travel to become slightly different people.",
        FutureForecast = Pick(r, new[]
        {
            "A mountain trip recharges you more than a beach this year.",
            "A foreign opportunity (study/work) brushes past — keep documents updated.",
            "Solo trip is medicine. Group trip is entertainment. Pick correctly.",
            "Re-visiting a childhood place unlocks something emotional."
        }),
        FunnyTip = "Bookmark one country per year. Stars approve. 🗺️"
    };

    private DomainInsight BuildFamily(AstroProfile a, Random r) => new()
    {
        Domain = "Family",
        Emoji = "🏡",
        Score = Score(r, 60, 95),
        Headline = $"Moon influence on your chart says family is both your roots and your homework.",
        Detail = "You carry one parent's strength and one parent's wound. Healing one heals both.",
        FutureForecast = Pick(r, new[]
        {
            "A misunderstanding with an elder resolves itself if you make the first call.",
            "Sibling/cousin energy gets stronger this year. Lean in.",
            "A family financial decision needs your voice — don't stay silent.",
            "Home setup changes (move/renovation) within 18 months."
        }),
        FunnyTip = "Call your mom. Right now. Yes, before lunch. 📞"
    };

    private static string GrowthLesson(int n) => n switch
    {
        1  => "independence",
        2  => "patience and partnership",
        3  => "joyful expression",
        4  => "discipline",
        5  => "freedom with responsibility",
        6  => "service without burnout",
        7  => "trust in the unseen",
        8  => "power without ego",
        9  => "letting go gracefully",
        11 => "intuition over logic",
        22 => "building the impossible",
        33 => "love without conditions",
        _  => "becoming yourself"
    };

    private static IReadOnlyList<string> RoastsFor(AstroProfile a) => a.ZodiacSign switch
    {
        "Aries"       => new[] { "Aries, your patience expired in 2007.", "You opened 14 tabs and started a fight.", "Stop replying in 2 seconds. Mystery is free." },
        "Taurus"      => new[] { "Taurus, your couch is filing a missing-person report.", "You said 'one bite' and finished the whole thing.", "Stubborn is not a personality, baba." },
        "Gemini"      => new[] { "Gemini, both of you should agree first.", "You forgot what you said 4 minutes ago.", "Your group chats deserve hazard pay." },
        "Cancer"      => new[] { "Cancer, you cried at a yogurt ad.", "Your blanket has emotional support status.", "You overthought the overthinking." },
        "Leo"         => new[] { "Leo, the spotlight asked for a break.", "You posted, deleted, posted again.", "Mirror selfies are not a hobby." },
        "Virgo"       => new[] { "Virgo, the spreadsheet for fun activities is concerning.", "Stop fixing people who didn't apply.", "Your inner critic needs HR." },
        "Libra"       => new[] { "Libra, you've been 'about to decide' since Tuesday.", "Your indecision needs a meeting.", "Stop ghosting your own opinions." },
        "Scorpio"     => new[] { "Scorpio, stalking is not investing.", "You blocked, unblocked, blocked again.", "Therapy or revenge — pick one, baba." },
        "Sagittarius" => new[] { "Sagittarius, 'I'll text you back' is your war crime.", "Commitment found you boring.", "Your honesty needs a softener." },
        "Capricorn"   => new[] { "Capricorn, you scheduled rest. That's not rest.", "You worked through a holiday again.", "Even your fun has a KPI." },
        "Aquarius"    => new[] { "Aquarius, you're not 'different', you're avoidant.", "You explained, no one asked.", "Feelings called. You blocked them." },
        _             => new[] { "Pisces, the daydream is not the plan.", "You confused vibes for budgeting.", "Cry-shower hours are over." }
    };

    private static IReadOnlyList<string> AdviceFor(AstroProfile a) => new[]
    {
        $"Wear {a.LuckyColor.ToLower()} today, even if it's just socks.",
        $"Important calls? Wait till {a.LuckyDay}.",
        $"Your number is {a.LuckyNumber}. Use it on something small — a sip, a step, a save.",
        "Drink water before your first opinion.",
        "Don't argue before lunch.",
        "Write down one thing you're grateful for. Saturn audits these."
    };

    private static readonly string[] Mantras =
    {
        "I am exactly where the universe wanted me, just one good habit ahead.",
        "I attract calm, clarity, and slightly better Wi-Fi.",
        "I trust the timing of my life. Even the awkward parts.",
        "I am not behind. I am unfolding.",
        "Money, peace and biryani find me easily.",
        "I am the main character, but a kind one."
    };

    private static List<string> BuildFunFacts(AstroProfile a, UserProfile u)
    {
        return new List<string>
        {
            $"You have been alive for {a.DaysAlive:N0} days. Your heart has beaten roughly {a.HeartbeatsApprox:N0} thousand times.",
            $"In Chinese astrology, you are a {a.ChineseZodiac}.",
            $"Your soul vibe: {a.SoulVibe}",
            $"Lucky color: {a.LuckyColor} • Lucky day: {a.LuckyDay} • Lucky number: {a.LuckyNumber}",
            $"Life Path {a.LifePathNumber} — only ~{LifePathRarity(a.LifePathNumber)}% of humans share this.",
        };
    }

    private static double LifePathRarity(int n) => n switch
    {
        11 => 3.0, 22 => 1.5, 33 => 0.5, _ => 11.0
    };
}
