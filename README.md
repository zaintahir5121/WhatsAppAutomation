# AI Baba's Crystal Ball — `aibabag.com` 🔮

A funny, conversational, voice-first **ASP.NET Core 8 MVC** app that reads your stars from your **Google account birthday** and chats with you in an old-guru voice.

> Codename: **AI Baba G** — the AI guru you didn't know you needed.

---

## ✨ What it does (v2)

1. **Sign in with Google.** We auto-fetch name, email, profile photo, **birthday**, and gender (with consent) via Google People API. No form-filling for the user.
2. **Personalized cosmic dashboard** — generated **per user, per day**, by an open-source LLM (Llama 3 / Mistral / Phi-3 via Ollama) with a graceful template fallback. Two users with the same zodiac get *different* readings; the same user gets a *fresh* reading every day.
3. **Voice agent** — AI Baba **speaks** every card in an old-guru voice (low pitch, slower rate, prefers `en-IN` voices). The user can also **talk back via mic** (Web Speech API).
4. **Multi-domain insights** — Career, Health, Wealth, Education, Relationships, Personal Growth, Travel, Family — each with a score, headline, deep detail, future forecast, and a funny tip.
5. **Famous birthday-twins** — fetched **live from Wikipedia's REST API** with thumbnails and links. Cached in SQLite for 30 days.
6. **Daily roast / advice / mantra** — never repeated; LLM-generated daily.
7. **Engagement loop** — daily streak counter, persistent chat history, share/clipboard summary, regenerate-today button.

---

## 🧱 Tech stack

| Layer | Choice |
|---|---|
| Framework | ASP.NET Core 8 MVC |
| Auth | **Google OAuth** + cookie auth (60-day rolling) |
| Database | SQLite + Entity Framework Core 8 |
| LLM (real AI) | **Ollama** (recommended) or any **OpenAI-compatible** endpoint |
| LLM fallback | Built-in per-user-per-day **TemplateInsightGenerator** |
| Voice (TTS) | Browser Web Speech API (Indian-English voice preferred) |
| Voice (STT) | Browser SpeechRecognition (Chrome / Edge) |
| Famous people | Wikipedia REST API (`/feed/onthisday/births`), cached |
| Hosting | IIS / Kestrel — full Windows VM guide below |

---

## 🚀 Run locally (without Google)

```bash
cd AiBabaG
dotnet run
# open http://localhost:5xxx
```

To test the full flow without Google credentials, in **Development** mode only:

```
http://localhost:5xxx/Account/DevLogin?email=you@test.com&name=You&dob=1995-08-15
```

(This endpoint returns 404 in Production.)

---

## 🔐 Set up Google sign-in

### 1) Create a Google OAuth client

1. Open [Google Cloud Console → Credentials](https://console.cloud.google.com/apis/credentials).
2. **Create credentials → OAuth client ID → Web application**.
3. **Authorized redirect URIs** — add all you'll use:
   - `https://aibabag.com/signin-google` (production)
   - `https://www.aibabag.com/signin-google` (if you use www)
   - `http://localhost:5000/signin-google` (local dev)
4. **OAuth consent screen → Scopes** — add the non-default scopes the app uses:
   - `https://www.googleapis.com/auth/user.birthday.read`
   - `https://www.googleapis.com/auth/user.gender.read`
5. While in Testing mode, add your email under **Test users**. Move to *Production* when you're ready.
6. Copy the **Client ID** and **Client Secret**.

### 2) Drop them into config

`appsettings.json` (or environment variables):

```json
"Authentication": {
  "Google": {
    "ClientId": "YOUR_CLIENT_ID",
    "ClientSecret": "YOUR_CLIENT_SECRET"
  }
}
```

Or env vars on IIS / systemd:

```
Authentication__Google__ClientId=...
Authentication__Google__ClientSecret=...
```

If both are empty, the app loads fine but `/Account/Login` will show a friendly setup page instead of crashing.

---

## 🤖 Plug in a real open-source AI model (Ollama)

This makes the **insights and chat replies** truly personalised — every user/day gets unique content from a real LLM.

In `appsettings.json`:

```json
"AiBaba": {
  "Provider": "ollama",
  "Endpoint": "http://localhost:11434",
  "Model": "llama3.1",
  "TimeoutSeconds": 25
}
```

For an OpenAI-compatible endpoint (LM Studio, llama.cpp server, vLLM):

```json
"AiBaba": {
  "Provider": "openai-compatible",
  "Endpoint": "http://localhost:8080",
  "Model": "your-model-name"
}
```

If the LLM is unreachable, the app **falls back to the per-user-per-day template** automatically — users always get a reply.

---

# 🪟 Full deployment guide — Windows VM + IIS + Ollama

This is what you'd do on a fresh **Windows Server 2019 / 2022** VM (or Windows 10/11 Pro) that hosts `aibabag.com`.

## A. Prerequisites on the Windows VM

1. **Open firewall ports**: 80, 443.
2. **Install IIS** with these features:
   - Web Server (IIS) → Web Server → Common HTTP Features (all)
   - Web Server (IIS) → Web Server → Application Development → **WebSocket Protocol**
   - Web Server (IIS) → Management Tools → **IIS Management Console**

   PowerShell one-liner (run as admin):
   ```powershell
   Install-WindowsFeature -Name Web-Server, Web-Common-Http, Web-WebSockets, Web-Mgmt-Console
   ```

3. **Install the .NET 8 ASP.NET Core Hosting Bundle** (NOT just the SDK):
   <https://dotnet.microsoft.com/download/dotnet/8.0> → "Hosting Bundle".
   This installs the `AspNetCoreModuleV2` IIS module that hosts your app.

   Restart IIS afterwards:
   ```powershell
   net stop was /y; net start w3svc
   ```

## B. Install Ollama on the same Windows VM

1. Download Ollama for Windows: <https://ollama.com/download/windows>. Run the MSI.
2. Ollama installs as a **Windows service** that auto-starts and listens on `http://127.0.0.1:11434`.
3. Open PowerShell and pull a model. Pick based on your VM RAM:
   - **8 GB RAM**: `ollama pull phi3` *(small, fast)*
   - **16 GB RAM**: `ollama pull llama3.1` *(8B — recommended)*
   - **32 GB+ RAM**: `ollama pull mistral` or `ollama pull llama3.1:70b` *(big)*

   ```powershell
   ollama pull llama3.1
   ollama run llama3.1 "Hello, are you alive?"
   ```

   (First pull is ~5 GB. Subsequent runs are instant.)

4. **Optional — make Ollama listen on all interfaces** if your AI server is on a different VM:
   - Set system environment variable `OLLAMA_HOST=0.0.0.0:11434`.
   - Restart the Ollama service: `Get-Service ollama | Restart-Service`.
   - Open Windows Firewall port 11434 (only if you really need remote access).

## C. Get the app onto the VM

On your dev machine (or a build agent):

```powershell
git clone https://github.com/yourname/aibabag.git
cd aibabag\AiBabaG
dotnet publish -c Release -o C:\inetpub\aibabag
```

Then either upload the `C:\inetpub\aibabag` folder to the Windows VM (zip / RDP / SMB), or run the same command on the Windows VM directly.

The folder must contain `AiBabaG.dll`, `web.config`, `appsettings.json`, `wwwroot\…`. The `web.config` is already correct — don't edit unless you know what you're doing.

## D. Configure the app on the VM

Edit `C:\inetpub\aibabag\appsettings.json`:

```json
{
  "ConnectionStrings": { "Default": "Data Source=App_Data\\aibaba.db" },
  "Authentication": {
    "Google": {
      "ClientId": "...your client id...",
      "ClientSecret": "...your client secret..."
    }
  },
  "AiBaba": {
    "Provider": "ollama",
    "Endpoint": "http://127.0.0.1:11434",
    "Model": "llama3.1"
  }
}
```

Then create the data folder:
```powershell
New-Item -ItemType Directory -Path C:\inetpub\aibabag\App_Data
```

## E. Create the IIS site

In **IIS Manager**:

1. **Application Pools → Add Application Pool**:
   - Name: `AiBabaGPool`
   - .NET CLR version: **No Managed Code**
   - Managed pipeline: Integrated
   - Start mode: AlwaysRunning
2. Right-click `AiBabaGPool` → **Advanced Settings**:
   - Identity: `ApplicationPoolIdentity` (default is fine)
   - Idle Time-out: **0** (so the AI doesn't get unloaded after 20 min)
3. **Sites → Add Website**:
   - Site name: `aibabag.com`
   - Application pool: `AiBabaGPool`
   - Physical path: `C:\inetpub\aibabag`
   - Binding: `http`, port `80`, host name `aibabag.com` (and add `www.aibabag.com`)
4. **Permissions** — give the pool R/W access to the App_Data folder:
   ```powershell
   icacls C:\inetpub\aibabag\App_Data /grant "IIS AppPool\AiBabaGPool:(OI)(CI)M"
   ```

## F. HTTPS for `aibabag.com`

Pick one:

- **win-acme** (free, automated Let's Encrypt for IIS) — recommended:
  ```powershell
  Invoke-WebRequest https://www.win-acme.com/ -OutFile $env:TEMP\wacs.zip
  Expand-Archive $env:TEMP\wacs.zip -DestinationPath C:\wacs
  C:\wacs\wacs.exe
  ```
  Choose `N` (create new certificate from IIS) → pick the `aibabag.com` site → it issues + installs the cert and adds an https binding automatically. Renewal is auto-scheduled.

- Or upload a paid `.pfx` cert: IIS → Server → Server Certificates → Import.

After HTTPS is live, **add the redirect URI in Google Cloud Console** to use `https://aibabag.com/signin-google`.

## G. DNS

In your domain registrar:

| Type | Name | Value |
|------|------|-------|
| A    | @    | YOUR_VM_PUBLIC_IP |
| A    | www  | YOUR_VM_PUBLIC_IP |

(Or `CNAME www → aibabag.com` if your registrar supports apex CNAMEs.)

## H. First boot

1. Visit `https://aibabag.com` in a browser.
2. Click **Continue with Google**.
3. Approve the consent screen (it shows your app icon + the birthday/gender scopes).
4. You should land on the dashboard with your reading. The badge in the header should say **AI-generated** if Ollama is reachable, or **Cosmic template** if not.

## I. Updating the app later

```powershell
# On dev box
dotnet publish -c Release -o C:\publish\aibabag

# Stop the pool, copy, restart
Stop-WebAppPool -Name AiBabaGPool
robocopy C:\publish\aibabag C:\inetpub\aibabag /MIR /XD App_Data
Start-WebAppPool -Name AiBabaGPool
```

The SQLite DB and your `appsettings.json` survive because we excluded `App_Data` and never overwrite the prod settings (use environment variables for secrets if you prefer).

## J. Troubleshooting checklist

| Symptom | Likely cause |
|---------|--------------|
| 502.5 / app fails to start | Hosting Bundle not installed, or pool isn't "No Managed Code" |
| Google sign-in error 400 | Redirect URI in Google Cloud doesn't match the actual URL exactly |
| Birthday not auto-fetched | Birthday scope not added in OAuth consent screen, or user has no birthday on Google profile (the app then asks once) |
| Source pill says "Cosmic template" instead of "AI-generated" | Ollama isn't running, or `Endpoint`/`Model` mismatch. Test with `curl http://127.0.0.1:11434/api/tags` |
| Voice doesn't speak | Browser muted / TTS off in OS / Safari may need a user gesture first |
| Mic button does nothing | Browser is not Chrome/Edge, or page not on HTTPS (mic requires secure origin) |

---

## 🐧 Bonus: Linux deployment

```bash
dotnet publish -c Release -o /var/www/aibabag
sudo systemctl enable --now aibabag.service
```

Sample `aibabag.service`:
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

Reverse-proxy with Nginx → `proxy_pass http://127.0.0.1:5000;`. Run Ollama on Linux with `curl -fsSL https://ollama.com/install.sh | sh && ollama pull llama3.1`.

---

## 🗂 Project layout

```
AiBabaG/
├── Controllers/
│   ├── HomeController.cs           # auth-only dashboard
│   ├── ChatController.cs           # POST /Chat/send (uses signed-in user)
│   └── AccountController.cs        # Google login/callback/birthday/logout/devlogin
├── Data/
│   └── AppDbContext.cs             # EF Core + SQLite (Users, ChatMessages, FamousPeople, DailyReadings)
├── Models/
│   ├── UserProfile.cs              # GoogleId/Email/AvatarUrl/BirthDate/Streak
│   ├── ChatMessage.cs
│   ├── FamousPerson.cs             # cached Wikipedia rows
│   ├── DailyReadingCache.cs        # JSON-serialised report per user/day
│   ├── AstroProfile.cs
│   ├── InsightReport.cs
│   └── ViewModels.cs
├── Services/
│   ├── AstroEngine.cs              # zodiac, life path, lucky stuff
│   ├── IInsightGenerator.cs
│   ├── LlmInsightGenerator.cs      # Ollama / OpenAI-compatible — JSON mode
│   ├── TemplateInsightGenerator.cs # per-user/per-day fragment composer
│   ├── IAiBabaService.cs           # chat abstraction
│   ├── LlmAiBabaService.cs         # Ollama / OpenAI-compatible chat
│   ├── TemplateAiBabaService.cs    # offline conversational engine
│   ├── WikipediaFamousPeopleService.cs
│   ├── GooglePeopleService.cs      # birthday/gender via People API
│   ├── AiBabaOptions.cs
│   └── AuthFlags.cs
├── Views/
│   ├── Home/{Index,Dashboard,About,Privacy,Error}.cshtml
│   ├── Account/{Birthday,LoginSetup}.cshtml
│   └── Shared/{_Layout,Error}.cshtml
├── wwwroot/
│   ├── css/site.css                # cosmic theme + voice/avatar UI
│   └── js/{site,chat,voice}.js     # voice.js: TTS old-baba + STT mic
├── appsettings.json                # Google + AiBaba config slots
├── web.config                      # IIS hosting (AspNetCoreModuleV2)
└── Program.cs                      # DI, EF, Google auth, generator selection
```

---

## 🔐 Privacy

- We store: Google ID, email, name, profile photo URL, birthday, optional gender/locale/place — in **SQLite on this server**.
- One auth cookie (`aibaba_auth`), 60-day sliding expiry, HttpOnly, SameSite=Lax.
- Wikipedia thumbnails load directly from `upload.wikimedia.org`.
- LLM messages only leave the server if you point `AiBaba.Endpoint` to a non-local host. Default config uses **localhost Ollama** — fully private.
- Voice TTS/STT runs **in the browser** — audio never reaches the server.
- All AI replies pass a system prompt that forbids medical / legal / financial advice.

For entertainment only — no medical, legal, or financial advice. ☕✨
