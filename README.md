# AI Baba's Crystal Ball — `aibabag.com` 🔮

A funny, conversational, production-ready **ASP.NET Core 8 MVC** app that reads
your stars from your birth date and chats with you like a slightly-cheeky
Indian astrology guru.

> Built around the domain **aibabag.com** — *AI Baba G* (the AI guru you didn't know you needed).

---

## ✨ What it does

1. **You enter your birth date.** Baba calculates:
   - Western zodiac sign + element + ruling planet + modality
   - Chinese zodiac animal
   - Numerological **Life Path** number
   - Lucky color / day / number
   - Soul vibe + days alive + heartbeat estimate

2. **Famous birthday twins** — fetched **live from Wikipedia**'s open
   `On This Day → Births` API (no API key, no hardcoded list), with thumbnails
   and Wikipedia links, cached in SQLite for 30 days per (month, day).

3. **Multi-domain insights:** Career, Health, Wealth, Education, Relationships,
   Personal Growth, Travel, Family — each with a score, headline, deep detail,
   future forecast, and a funny tip.

4. **Daily roast / advice / mantra** that changes per user per day (deterministic
   so reloads don't flicker, fresh every dawn).

5. **Conversational chat with AI Baba** — open-source LLM ready (Ollama, any
   OpenAI-compatible endpoint) with a built-in offline **template engine**
   that works out-of-the-box if no LLM is configured.

6. **Engagement hooks:**
   - 🔥 Daily streak counter
   - 💾 Persistent chat history per user (SQLite)
   - 📸 Sharable summary card (Web Share API + clipboard fallback)
   - 🍪 Cookie keeps the user signed in for a year

---

## 🧱 Tech stack

| Layer        | Choice                                             |
|--------------|----------------------------------------------------|
| Framework    | ASP.NET Core 8 MVC                                 |
| Database     | SQLite via Entity Framework Core 8                 |
| Famous data  | Wikipedia REST API (`/feed/onthisday/births`)      |
| LLM (opt.)   | Ollama / any OpenAI-compatible chat-completions    |
| LLM fallback | Built-in **TemplateAiBabaService** (offline-safe)  |
| Hosting      | IIS / Kestrel (Linux) / any reverse proxy          |

---

## 🚀 Run locally

```bash
cd AiBabaG
dotnet run
```

Then open <http://localhost:5xxx> (port shown in the console).
SQLite DB `aibaba.db` is created automatically on first run.

---

## 🤖 Plug in an open-source LLM (optional)

Edit `appsettings.json`:

### Option A — Ollama (recommended, fully local)
```json
"AiBaba": {
  "Provider": "ollama",
  "Endpoint": "http://localhost:11434",
  "Model": "llama3.1"
}
```
Run `ollama serve` and `ollama pull llama3.1` (or `mistral`, `phi3`, `gemma2` etc).

### Option B — OpenAI-compatible endpoint (LM Studio, llama.cpp server, vLLM, etc.)
```json
"AiBaba": {
  "Provider": "openai-compatible",
  "Endpoint": "http://localhost:8080",
  "Model": "your-model-name",
  "ApiKey": ""
}
```

If the LLM is unreachable, the app **falls back to the template engine** automatically — users always get a reply.

---

## 🪟 Deploy to IIS (Windows Server)

1. Install the **.NET 8 ASP.NET Core Hosting Bundle** on the server:
   <https://dotnet.microsoft.com/download/dotnet/8.0>

2. From the project folder, publish:
   ```bash
   dotnet publish -c Release -o C:\inetpub\aibabag
   ```

3. In IIS Manager:
   - **Application Pool:** create one named `AiBabaGPool`, set
     **.NET CLR version → No Managed Code**.
   - **Site:** create a new site `aibabag.com` pointing to `C:\inetpub\aibabag`,
     bind to `aibabag.com` on port 80 (and 443 with SSL).
   - The `web.config` shipped with the app already wires up the
     `AspNetCoreModuleV2` handler.

4. Permissions:
   - Give `IIS AppPool\AiBabaGPool` **Read** access to the site folder.
   - Give it **Read/Write** to the folder where `aibaba.db` lives
     (default: site root). Easiest: create `App_Data\` and update the
     connection string to `Data Source=App_Data\aibaba.db`.

5. Outbound internet access is needed for the Wikipedia API. If your server
   blocks egress, the famous-twins section will gracefully degrade.

---

## 🐧 Deploy to Linux (Kestrel + Nginx)

```bash
dotnet publish -c Release -o /var/www/aibabag
sudo systemctl enable --now aibabag.service   # see sample below
```

Sample `systemd` unit:

```ini
[Unit]
Description=AI Baba G
After=network.target

[Service]
WorkingDirectory=/var/www/aibabag
ExecStart=/usr/bin/dotnet /var/www/aibabag/AiBabaG.dll
Restart=always
RestartSec=5
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5000
User=www-data

[Install]
WantedBy=multi-user.target
```

Reverse-proxy with Nginx → `proxy_pass http://127.0.0.1:5000;`.

---

## 🗂 Project layout

```
AiBabaG/
├── Controllers/
│   ├── HomeController.cs      # landing, dashboard, reset
│   └── ChatController.cs      # POST /Chat/send + GET /Chat/history/{id}
├── Data/
│   └── AppDbContext.cs        # EF Core, SQLite
├── Models/
│   ├── UserProfile.cs
│   ├── ChatMessage.cs
│   ├── FamousPerson.cs        # cached Wikipedia entries
│   ├── AstroProfile.cs
│   ├── InsightReport.cs       # multi-domain insight bundle
│   └── ViewModels.cs
├── Services/
│   ├── AstroEngine.cs                  # zodiac, life path, lucky stuff
│   ├── InsightEngine.cs                # career/health/wealth/...
│   ├── IAiBabaService.cs               # chat abstraction
│   ├── TemplateAiBabaService.cs        # offline conversational engine
│   ├── LlmAiBabaService.cs             # Ollama / OpenAI-compatible
│   ├── AiBabaOptions.cs                # appsettings binding
│   └── WikipediaFamousPeopleService.cs # live API + SQLite cache
├── Views/
│   ├── Home/{Index,Dashboard,About,Privacy}.cshtml
│   └── Shared/{_Layout,Error}.cshtml
├── wwwroot/
│   ├── css/site.css           # cosmic theme
│   └── js/{site,chat}.js
├── appsettings.json           # AiBaba provider settings + connection string
├── web.config                 # IIS hosting config
└── Program.cs                 # DI, EF setup, routing
```

---

## 🔐 Privacy / safety

- Stores only what the user types: name + birth date (+ optional birth time / place).
- Birthdays are stored **locally** in SQLite. No third-party telemetry.
- Wikipedia thumbnails are loaded directly from `upload.wikimedia.org`.
- All AI replies pass through a system prompt that explicitly forbids medical,
  legal, and financial advice.
- One non-tracking cookie (`aibaba_user_id`) — wipeable from `/Home/Reset`.

---

Made with chai, code & cosmic dust ☕✨
