using AiBabaG.Models;

namespace AiBabaG.Services;

/// <summary>
/// Per-user-per-day template generator. Produces unique combinations from large
/// fragment pools seeded by (user.GoogleId, dob, today, name). Two users with the
/// same zodiac get different readings; the same user gets different content tomorrow.
/// </summary>
public class TemplateInsightGenerator : IInsightGenerator
{
    public Task<(InsightReport report, string source)> GenerateAsync(
        UserProfile user, AstroProfile astro, IReadOnlyList<FamousPerson> twins, CancellationToken ct = default)
    {
        var seed = StableSeed(user, DateTime.UtcNow.Date);
        var rng = new Random(seed);

        var report = new InsightReport
        {
            Astro = astro,
            FamousTwins = twins.Take(12).ToList(),

            DailyRoast = Compose(rng, RoastSeeds, user, astro),
            DailyAdvice = Compose(rng, AdviceSeeds, user, astro),
            DailyMantra = Compose(rng, MantraSeeds, user, astro),

            Career        = MakeDomain(rng, "Career",         "💼", user, astro, CareerHead, CareerDetail, CareerForecast, CareerTip),
            Health        = MakeDomain(rng, "Health",         "🧘", user, astro, HealthHead, HealthDetail, HealthForecast, HealthTip),
            Wealth        = MakeDomain(rng, "Wealth",         "💰", user, astro, WealthHead, WealthDetail, WealthForecast, WealthTip),
            Education     = MakeDomain(rng, "Education",      "📚", user, astro, EduHead,    EduDetail,    EduForecast,    EduTip),
            Relationships = MakeDomain(rng, "Relationships",  "💞", user, astro, LoveHead,   LoveDetail,   LoveForecast,   LoveTip),
            Growth        = MakeDomain(rng, "Personal Growth","🌱", user, astro, GrowHead,   GrowDetail,   GrowForecast,   GrowTip),
            Travel        = MakeDomain(rng, "Travel",         "✈️", user, astro, TravelHead, TravelDetail, TravelForecast, TravelTip),
            Family        = MakeDomain(rng, "Family",         "🏡", user, astro, FamHead,    FamDetail,    FamForecast,    FamTip),

            FunFacts = new List<string>
            {
                $"You have been alive for {astro.DaysAlive:N0} days. Your heart has beaten roughly {astro.HeartbeatsApprox:N0} thousand times.",
                $"In Chinese astrology, {user.Name}, you are a {astro.ChineseZodiac}.",
                $"Your soul vibe today: {astro.SoulVibe}",
                $"Lucky for you today — color: {astro.LuckyColor}, day: {astro.LuckyDay}, number: {astro.LuckyNumber}.",
                Compose(rng, FunFactSeeds, user, astro)
            }
        };

        return Task.FromResult<(InsightReport, string)>((report, "template"));
    }

    private static int StableSeed(UserProfile u, DateTime day)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + (u.GoogleId ?? "").GetHashCode();
            h = h * 31 + (u.Email ?? "").ToLowerInvariant().GetHashCode();
            h = h * 31 + (u.BirthDate?.GetHashCode() ?? 0);
            h = h * 31 + (u.Name ?? "").ToLowerInvariant().GetHashCode();
            h = h * 31 + day.GetHashCode();
            return h;
        }
    }

    private static T Pick<T>(Random r, IReadOnlyList<T> list) => list[r.Next(list.Count)];

    private static DomainInsight MakeDomain(
        Random r, string name, string emoji, UserProfile u, AstroProfile a,
        IReadOnlyList<string> heads, IReadOnlyList<string> details,
        IReadOnlyList<string> forecasts, IReadOnlyList<string> tips)
    {
        return new DomainInsight
        {
            Domain = name,
            Emoji = emoji,
            Score = r.Next(55, 96),
            Headline = Compose(r, heads, u, a),
            Detail = Compose(r, details, u, a),
            FutureForecast = Compose(r, forecasts, u, a),
            FunnyTip = Compose(r, tips, u, a)
        };
    }

    private static string Compose(Random r, IReadOnlyList<string> pool, UserProfile u, AstroProfile a)
    {
        var t = pool[r.Next(pool.Count)];

        var bodyFuel = a.Element switch
        {
            "Fire" => "adrenaline",
            "Water" => "emotion",
            "Earth" => "fuel",
            _ => "thoughts"
        };
        var bodyAdj = a.Element switch
        {
            "Fire" => "high voltage",
            "Water" => "tide-driven",
            "Earth" => "sturdy",
            _ => "restless"
        };
        var studyVibe = a.Element switch
        {
            "Fire" => "burst learner — sprints, not marathons",
            "Earth" => "slow learner, strong finisher",
            "Air" => "fast learner, weak finisher",
            _ => "intuitive learner — vibes-first, syllabus second"
        };
        var loveStyle = a.Element switch
        {
            "Fire" => "wildfire",
            "Water" => "tide",
            "Earth" => "fortress",
            _ => "playlist"
        };
        var loveLang = a.Element switch
        {
            "Fire" => "energy",
            "Water" => "presence",
            "Earth" => "small acts of care",
            _ => "well-chosen words"
        };
        var growthLesson = a.LifePathNumber switch
        {
            1 => "independence",
            2 => "patience and partnership",
            3 => "joyful expression",
            4 => "discipline",
            5 => "freedom with responsibility",
            6 => "service without burnout",
            7 => "trust in the unseen",
            8 => "power without ego",
            9 => "letting go gracefully",
            11 => "intuition over logic",
            22 => "building the impossible",
            33 => "love without conditions",
            _ => "becoming yourself"
        };
        var rare = a.LifePathNumber switch { 11 => "3", 22 => "1.5", 33 => "0.5", _ => "11" };

        return t
            .Replace("{name}", u.Name ?? "beta")
            .Replace("{sign}", a.ZodiacSign)
            .Replace("{planet}", a.RulingPlanet)
            .Replace("{element}", a.Element)
            .Replace("{lp}", a.LifePathNumber.ToString())
            .Replace("{chineseZ}", a.ChineseZodiac)
            .Replace("{bodyFuel}", bodyFuel)
            .Replace("{bodyAdj}", bodyAdj)
            .Replace("{studyVibe}", studyVibe)
            .Replace("{loveStyle}", loveStyle)
            .Replace("{loveLang}", loveLang)
            .Replace("{growthLesson}", growthLesson)
            .Replace("{rare}", rare);
    }

    // --- Fragment pools (no two cards will ever read the same way) ---

    private static readonly string[] RoastSeeds =
    {
        "{name}, your {sign} energy opened 12 tabs and started a fight with one of them.",
        "Be honest {name}, you said 'I'll start tomorrow' so many times that tomorrow filed a complaint.",
        "{sign} alert: you re-read your old messages and got embarrassed at yourself again.",
        "Beta {name}, {planet} is judging your screen time today.",
        "You're not 'busy', you're avoiding three emails and one conversation.",
        "{name}, your sleep schedule is a fictional concept at this point.",
        "Your idea of self-care is buying things on sale and calling it therapy.",
        "{name}, even your overthinking has overthinking.",
        "Stars say: stop replying with 'haha' when you actually mean 'oh god'.",
        "{sign}s like you, {name}, schedule rest like it's a meeting. That's not rest."
    };

    private static readonly string[] AdviceSeeds =
    {
        "{name}, drink one full glass of water before your first opinion today.",
        "Wear something with a hint of your lucky color, even if it's socks.",
        "Send the message you've been drafting in your head. {planet} approves.",
        "Walk for 10 minutes after your next meal — Saturn rewards small habits.",
        "Do the boring task first today. Future-you is begging.",
        "Don't argue before lunch. Stars said.",
        "Make eye contact with the universe — i.e. step outside for 60 seconds.",
        "Write down three things you're grateful for. {planet} audits these.",
        "{name}, schedule one thing that scares you mildly this week.",
        "Reply to the one text you've been ignoring. Yes, that one."
    };

    private static readonly string[] MantraSeeds =
    {
        "I am exactly where the universe wanted me — just one good habit ahead.",
        "I attract calm, clarity, and slightly better Wi-Fi.",
        "I trust the timing of my life, even the awkward parts.",
        "I am not behind. I am unfolding.",
        "Money, peace, and good food find me easily.",
        "I am the main character — but a kind one.",
        "My breath is my anchor; my intuition is my compass.",
        "I do less, better, today.",
        "I close loops. Open hearts. Mute drama.",
        "I deserve gentleness. Especially from myself."
    };

    // CAREER
    private static readonly string[] CareerHead =
    {
        "{planet} is hyping up your career chart today, {name}.",
        "Your {sign} ambition meets a calmer rhythm this week.",
        "Career-wise, the universe just bumped your priority queue.",
        "Saturn nods at you, {name}. Steady moves win this season.",
        "Mid-week shift: leadership energy lands on your shoulders.",
        "Quiet credibility is building behind the scenes for you."
    };
    private static readonly string[] CareerDetail =
    {
        "You lead from the front. Boredom is your real enemy — keep the work textured.",
        "Slow, structured execution is your love language at work.",
        "Networking is your superpower. Your DMs are basically a job board.",
        "Empathy + craft is your career edge — don't suppress either.",
        "{planet}-types like you do best when there's a story behind the work.",
        "Visible work matters more than perfect work this quarter."
    };
    private static readonly string[] CareerForecast =
    {
        "Within ~90 days a senior somewhere notices your work. Be slightly extra in meetings.",
        "A side project you ignore today pays better than your job by next year.",
        "A role-shift surfaces around your next birthday. Say yes faster than you usually do.",
        "Mercury whispers: refresh LinkedIn this week — opportunity is sniffing around.",
        "An older colleague reappears with a door cracked open. Walk through it.",
        "You'll outgrow one current responsibility and inherit two better ones."
    };
    private static readonly string[] CareerTip =
    {
        "Dress one notch nicer than your laziness wants. Stars notice.",
        "Send a 1-paragraph 'here's what I shipped' note to your manager today.",
        "Fix the boring bug nobody else wants. Karma compiles.",
        "Mute the ego inbox; subscribe to the curiosity newsletter.",
        "Pick one skill to go deep on for 90 days. Watch what happens."
    };

    // HEALTH
    private static readonly string[] HealthHead =
    {
        "Your {element} body type runs on {bodyFuel}. Today, ease the throttle.",
        "{sign} body energy: {bodyAdj} system. Hydrate first, opinions later.",
        "Today rewards micro-movement, not grand fitness plans.",
        "Sleep before midnight tonight; {planet} is doing inventory.",
        "Stress sneaks in via your shoulders. Let them down."
    };
    private static readonly string[] HealthDetail =
    {
        "Adrenaline runs you. Watch acidity, sleep, and overtraining.",
        "Strong stamina, but the neck/back complain when you over-sit.",
        "Mind faster than body. Breathwork > caffeine. Trust me.",
        "Hydration and feet care matter more than you think.",
        "Digestion is your weather forecast — listen to it."
    };
    private static readonly string[] HealthForecast =
    {
        "Energy peaks if you actually sleep before midnight 3 nights this week.",
        "A small daily walk compounds into a noticeable glow-up by next quarter.",
        "Mid-year, your gut will thank you for cutting one mid-night snack habit.",
        "Stretch routine adopted this month sticks for years."
    };
    private static readonly string[] HealthTip =
    {
        "Water > everything. Yes, even chai. (Almost.)",
        "Sun on your face for 10 minutes today.",
        "Walk during one phone call today.",
        "Two minutes of stretching before bed — non-negotiable."
    };

    // WEALTH
    private static readonly string[] WealthHead =
    {
        "Lakshmi-Saturn combo for you today: patient money, not lottery money.",
        "Your Life Path {lp} loves slow, compounding, boring wealth.",
        "{planet} respects your money when you respect it back.",
        "Cashflow karma audits your last three impulse buys today.",
        "Money is shy this week — meet it with a plan, not a pitch."
    };
    private static readonly string[] WealthDetail =
    {
        "Born to lead income streams. Solo ventures eventually beat salaried life.",
        "Money flows through partnerships. Choose collaborators carefully.",
        "Creative income, content, communication — your wallet loves words.",
        "Stable, structured, real-estate vibes. Boring builds wealth.",
        "Multiple streams or you'll get bored and broke. Diversify."
    };
    private static readonly string[] WealthForecast =
    {
        "An unexpected income source opens within 6-9 months. Don't insult small beginnings.",
        "Avoid one big lifestyle upgrade this year — that money is meant to multiply.",
        "Investing systematically beats one 'genius' bet. Saturn likes SIPs.",
        "A bonus or repayment surprises you near a Full Moon."
    };
    private static readonly string[] WealthTip =
    {
        "Stop checking the stock app every 4 minutes. Stars said so.",
        "Track every spend for 30 days. Watch how Lakshmi reacts.",
        "Round up one purchase to the nearest hundred and save the difference.",
        "Cancel one subscription you forgot you had today."
    };

    // EDUCATION
    private static readonly string[] EduHead =
    {
        "{planet}'s student vibe: {studyVibe}.",
        "Your {sign} learning rhythm wants stories, not slides.",
        "Mercury whispers: a course you start now pays back hard in 18 months.",
        "Learning is a sport for {sign}s today. Sweat a little."
    };
    private static readonly string[] EduDetail =
    {
        "You learn fastest when there's a story or a stake. Pure rote is your enemy.",
        "Find a teacher who entertains; your IQ goes up 20 points instantly.",
        "Skill-stacking beats degree-stacking for your chart.",
        "Your retention spikes after 25-min focus + 5-min break cycles."
    };
    private static readonly string[] EduForecast =
    {
        "Mentorship arrives in disguise this year — possibly someone younger than you.",
        "An old book or topic re-enters your life and finally clicks.",
        "A certification or course you start in this season pays back hard in 24 months."
    };
    private static readonly string[] EduTip =
    {
        "Read 10 pages a day. Saturn checks.",
        "Teach what you just learned to someone — even a rubber duck.",
        "Write one paragraph summary of what you studied today."
    };

    // LOVE
    private static readonly string[] LoveHead =
    {
        "Venus says {sign} loves like a {loveStyle} today.",
        "Your love language is {loveLang}, {name}. Use it gently.",
        "Soft signal: someone is thinking about you while you read this.",
        "Hearts are tender today. Speak in plain, kind sentences."
    };
    private static readonly string[] LoveDetail =
    {
        "Intense, fast, sometimes impatient. Your love language is energy.",
        "Loyal to the bone. Slow to start, hard to lose.",
        "You fall in love with conversations more than faces.",
        "Empath in love. Boundaries are your homework."
    };
    private static readonly string[] LoveForecast =
    {
        "Someone from your past re-enters around the next eclipse. Decide consciously.",
        "A meaningful connection sparks in a non-romantic setting (work, hobby, travel).",
        "If single — a Water/Earth sign brings peace, a Fire/Air sign brings chaos.",
        "Your friendships level up this year. Some become chosen family."
    };
    private static readonly string[] LoveTip =
    {
        "Reply to that one text you've been ignoring.",
        "Ask one question and just listen for two minutes.",
        "Do a small kind thing without telling them.",
        "Compliment someone specifically — not generically."
    };

    // GROWTH
    private static readonly string[] GrowHead =
    {
        "Life Path {lp}: your soul came to learn {growthLesson}.",
        "{planet} is your stretch coach this season, {name}.",
        "You grow fastest when slightly uncomfortable. Today qualifies.",
        "An identity-shift is brewing — be patient with the cocoon."
    };
    private static readonly string[] GrowDetail =
    {
        "What you defended at 22 won't define you at 32.",
        "Comfort is sweet, but it doesn't sculpt anything.",
        "You learn through cycles, not lines. Loop on purpose.",
        "Your weakness is your assignment. Your strength is your gift."
    };
    private static readonly string[] GrowForecast =
    {
        "A 'small' decision this month changes the next 5 years. Don't autopilot.",
        "Saturn return / mid-life cycle is friendlier than people scared you about.",
        "A long walk weekly is non-negotiable for your chart this year."
    };
    private static readonly string[] GrowTip =
    {
        "Touch grass, baba says.",
        "Journal three lines tonight. No editing.",
        "Forgive one person silently today — it frees you, not them."
    };

    // TRAVEL
    private static readonly string[] TravelHead =
    {
        "{sign} + {chineseZ}: passport always one stamp away from happiness.",
        "Travel is medicine for your {element} body this year.",
        "{planet} is whispering 'go somewhere small but real' this season."
    };
    private static readonly string[] TravelDetail =
    {
        "You don't travel to see places — you travel to become slightly different people.",
        "Solo trips are medicine. Group trips are entertainment. Pick correctly.",
        "Re-visit a childhood place once — it'll unlock something you forgot.",
        "Mountains over beaches recharge you faster this year."
    };
    private static readonly string[] TravelForecast =
    {
        "A foreign opportunity (study/work) brushes past — keep documents updated.",
        "A weekend trip to a quiet place rewrites a stuck chapter for you.",
        "A friend's plan becomes your unlock — say yes to the next trip pitch."
    };
    private static readonly string[] TravelTip =
    {
        "Bookmark one country per year. Stars approve.",
        "Pack one item less than you think you need.",
        "Leave your phone in airplane mode for one full day on your next trip."
    };

    // FAMILY
    private static readonly string[] FamHead =
    {
        "Moon influence on your chart: family is both your roots and your homework.",
        "You carry one parent's strength and one parent's wound, {name}.",
        "Healing one family pattern frees three generations. Yours included.",
        "Family chat needs your warmth this week."
    };
    private static readonly string[] FamDetail =
    {
        "Sibling/cousin energy gets stronger this year. Lean in.",
        "An elder needs your patience more than your advice.",
        "A family financial decision needs your voice — don't stay silent.",
        "Home setup changes (move/renovation) within 18 months."
    };
    private static readonly string[] FamForecast =
    {
        "A misunderstanding with an elder resolves itself if you make the first call.",
        "Family WhatsApp drama is a passing cloud — don't argue, observe.",
        "An old family ritual re-enters your life and feels surprisingly grounding."
    };
    private static readonly string[] FamTip =
    {
        "Call your mother. Right now. Yes, before lunch.",
        "Send a childhood photo to a sibling today.",
        "Say 'thank you' to a parent for one specific tiny thing."
    };

    private static readonly string[] FunFactSeeds =
    {
        "Only ~{rare}% of people share your exact Life Path {lp}.",
        "{planet} rules just two zodiac signs in classical astrology.",
        "Your sign appears in 2 out of every 24 humans you meet, {name}.",
        "{sign}s tend to remember songs better than dates. Coincidence? No."
    };
}
