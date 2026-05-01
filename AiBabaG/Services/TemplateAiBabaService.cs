using AiBabaG.Models;

namespace AiBabaG.Services;

/// <summary>
/// Fully offline, deterministic AI Baba that mimics conversational replies.
/// Used as default and as fallback when the LLM provider is unavailable.
/// </summary>
public class TemplateAiBabaService : IAiBabaService
{
    // Order matters: more specific intents come first.
    private static readonly (string intent, string[] keywords, string emoji)[] Intents =
    {
        ("roast",         new[]{"roast","insult","make fun","savage","make me cry"}, "😂"),
        ("career",        new[]{"job","career","work","boss","office","promotion","salary","resign","interview"}, "💼"),
        ("love",          new[]{"love","crush","relationship","boyfriend","girlfriend","wife","husband","ex ","ex,","ex.","ex?","date","marry","marriage","partner"}, "💞"),
        ("money",         new[]{"money","wealth","rich","invest","stock","crypto","loan","emi","fd","sip","bank","income","savings"}, "💰"),
        ("health",        new[]{"health","sick","gym","weight","sleep","tired","stress","anxiety","headache","fitness","diet"}, "🧘"),
        ("study",         new[]{"exam","study","college","school","course","class","subject","admission","upsc","jee","neet","gate","placement"}, "📚"),
        ("family",        new[]{"family","mom","dad","mother","father","brother","sister","parents","home","kid"}, "🏡"),
        ("travel",        new[]{"travel","trip","passport","visa","abroad","foreign","flight","tour","vacation"}, "✈️"),
        ("future",        new[]{"future","next year","destiny","fate","tomorrow","when will","what will happen"}, "🔮"),
        ("hi",            new[]{"hi ","hello","hey","namaste","pranam","sup ","good morning","good evening"}, "🙏"),
    };

    public Task<ChatReplyVm> ReplyAsync(UserProfile user, AstroProfile astro, string userMessage,
        IReadOnlyList<ChatMessage> history, CancellationToken ct = default)
    {
        var msg = (userMessage ?? "").Trim();
        var lower = msg.ToLowerInvariant();
        var (intent, emoji) = DetectIntent(lower);
        var seed = StableSeed(user, msg, history.Count);
        var rng = new Random(seed);

        var reply = intent switch
        {
            "hi"     => Greeting(user, astro, rng),
            "career" => CareerReply(user, astro, rng),
            "love"   => LoveReply(user, astro, rng),
            "money"  => MoneyReply(user, astro, rng),
            "health" => HealthReply(user, astro, rng),
            "study"  => StudyReply(user, astro, rng),
            "family" => FamilyReply(user, astro, rng),
            "travel" => TravelReply(user, astro, rng),
            "future" => FutureReply(user, astro, rng),
            "roast"  => RoastReply(user, astro, rng),
            _        => GenericReply(user, astro, msg, rng)
        };

        return Task.FromResult(new ChatReplyVm
        {
            Reply = reply,
            Intent = intent,
            MoodEmoji = emoji,
            At = DateTime.UtcNow
        });
    }

    private static (string intent, string emoji) DetectIntent(string lower)
    {
        foreach (var (intent, kws, emoji) in Intents)
            if (kws.Any(k => lower.Contains(k))) return (intent, emoji);
        return ("general", "🔮");
    }

    private static int StableSeed(UserProfile u, string msg, int historyLen)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + u.Id.GetHashCode();
            h = h * 31 + (msg ?? "").ToLowerInvariant().GetHashCode();
            h = h * 31 + historyLen.GetHashCode();
            h = h * 31 + DateTime.UtcNow.Hour;
            return h;
        }
    }

    private static T Pick<T>(Random r, T[] arr) => arr[r.Next(arr.Length)];

    private static string Greeting(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"🙏 Pranam {u.Name}-ji. {a.RulingPlanet} is feeling chatty today. Ask anything.",
        $"Beta {u.Name}, AI Baba is awake. Coffee? Career? Crush? Pick one.",
        $"{a.ZodiacEmoji} A {a.ZodiacSign} walks into Baba's hut. What's on your mind?",
        $"Welcome back, {u.Name}. Streak: {u.VisitStreak} days. Stars are watching. 👀"
    });

    private static string CareerReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"Career-wise, {a.RulingPlanet} is in your corner. Expect a quiet upgrade in the next 90 days. Don't argue with seniors before {a.LuckyDay}.",
        $"You're a {a.ZodiacSign} ({a.Element}) — your career thrives where {(a.Element == "Fire" ? "you lead" : a.Element == "Earth" ? "you build" : a.Element == "Air" ? "you network" : "you create")}. Stop applying to roles that bore you.",
        $"Big career shift is brewing for you. Update your CV this {a.LuckyDay}. Saturn rewards the prepared.",
        $"Money in career follows mastery, not motion. Pick one skill, go deep for 90 days, watch what happens."
    });

    private static string LoveReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"In love, {a.ZodiacSign} loves like a {(a.Element == "Fire" ? "wildfire" : a.Element == "Water" ? "tide" : a.Element == "Earth" ? "fortress" : "playlist")}. Communicate boldly, but listen twice.",
        $"Venus says: someone is thinking about you when you read this. Don't text first — let them sweat one more day. 😏",
        $"Soulmate vibe: a Water/Earth sign brings you peace, a Fire/Air sign brings you chaos. Choose accordingly.",
        $"If single — eclipse season opens a door. If taken — small acts of attention beat one big gesture."
    });

    private static string MoneyReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"Money flow for Life Path {a.LifePathNumber} is best when you stop chasing 'fast' bets. SIP is boring but stars love boring.",
        $"An unexpected income opens within 6-9 months. Don't insult small beginnings — that ₹5k freelance becomes ₹5L.",
        $"Wealth tip: don't make big purchases on a {OppositeDay(a.LuckyDay)}. Just don't. Trust me.",
        $"Money respects respect. Track your spends for 30 days, watch how Lakshmi reacts."
    });

    private static string HealthReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"Your {a.Element} body type runs on {(a.Element == "Fire" ? "adrenaline" : a.Element == "Water" ? "emotion" : a.Element == "Earth" ? "fuel" : "thoughts")}. Sleep before midnight 3 nights a week — chart insists.",
        $"Hydrate. Stretch. Stop scrolling in bed. Three things, free of cost, prescribed by Baba.",
        $"Stress sneaks into your {(a.Element == "Air" ? "shoulders" : a.Element == "Fire" ? "jaw" : a.Element == "Earth" ? "lower back" : "chest")}. Breathwork > caffeine. Try 4-7-8 tonight.",
        $"A 10-minute walk after meals will outperform any supplement you've Googled this week. 🚶"
    });

    private static string StudyReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"Mercury says: you learn fastest when there's a story or a stake. Pure rote? You'll lose.",
        $"For exams, study in 25-min blocks with 5-min stretches. Your {a.ZodiacSign} attention thanks you.",
        $"If a course is calling you — say yes. Skill-stacking beats degree-stacking for your chart.",
        $"A mentor appears in disguise this year, possibly younger than you. Stay humble, Baba says. 🙏"
    });

    private static string FamilyReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"Call your mother. I'll wait. ☎️",
        $"A small misunderstanding with an elder resolves the moment YOU make the first move. Stars audited it.",
        $"Sibling/cousin energy strengthens this year — don't drift, reconnect.",
        $"Home setup changes within 18 months — moving, renovating, or rearranging. Plan, don't panic."
    });

    private static string TravelReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"Mountains > beaches for you this year. Altitude rebalances your {a.Element} body.",
        $"Keep documents updated — a foreign opportunity (study/work) brushes past in 2026 vibes.",
        $"Solo trip is medicine. Group trip is content. Choose what you actually need right now.",
        $"Re-visit a childhood place once — it'll unlock something you forgot you had."
    });

    private static string FutureReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"In 1 year: a quiet identity-shift. In 3: the version of you that today's you would envy. Keep going.",
        $"Saturn return / mid-life cycle is friendlier than people scared you about. You'll laugh in 2 years.",
        $"A small decision this month changes the next 5 years. Don't autopilot today.",
        $"Future-you wants you to start that thing you've been postponing. Yes. That one. 👀"
    });

    private static string RoastReply(UserProfile u, AstroProfile a, Random r) => Pick(r, new[]
    {
        $"{u.Name}, as a {a.ZodiacSign}, your idea of self-care is buying things on sale and calling it therapy. 💀",
        $"You said 'I'll start tomorrow' so many times that tomorrow filed a complaint.",
        $"Your phone screen time is technically a part-time job.",
        $"You're not 'busy', you're avoiding 3 emails and 1 conversation.",
        $"Be honest — you opened this app instead of doing what you were supposed to do. 🤡"
    });

    private static string GenericReply(UserProfile u, AstroProfile a, string msg, Random r) => Pick(r, new[]
    {
        $"Hmm... {a.RulingPlanet} hears you, {u.Name}. Tell Baba a bit more — career, love, money, study, health? Pick a lane.",
        $"That's a good question for a {a.ZodiacSign}. Stars need 30 more seconds — what exactly do you want to know?",
        $"Baba is sipping chai and listening 🍵. Be specific, beta. Stars don't do guesswork.",
        $"The crystal ball is glowing but blurry. Ask it like you mean it — one sharp question."
    });

    private static string OppositeDay(string lucky) => lucky switch
    {
        "Monday"    => "Saturday",
        "Tuesday"   => "Friday",
        "Wednesday" => "Sunday",
        "Thursday"  => "Monday",
        "Friday"    => "Tuesday",
        "Saturday"  => "Wednesday",
        _           => "Thursday"
    };
}
