# AIBabaG.Web

## Quick Start
```bash
dotnet restore
dotnet run
```

### What this app does
- Premium one-page consumer experience (landing + personalized cosmic page)
- Gmail OAuth login (Google auth package 8.0.4)
- Guest login for local debug
- Dynamic content generated from user profile + free APIs
- SQLite database auto-created/migrated on startup

### Dynamic data sources
- Hugging Face Inference API (text generation)
- Hugging Face YOLOS model endpoint (optional camera vibe)
- IP geolocation (`ipapi.co`)
- Wikipedia API for famous personalities

### Google OAuth setup
In `appsettings.json` configure:
```json
"Authentication": {
  "Google": {
    "ClientId": "...",
    "ClientSecret": "...",
    "EnableGoogleAuth": true
  }
}
```

Redirect URI:
- `https://localhost:7043/signin-google`

### Local debug mode
In `appsettings.Development.json`:
- `EnableGoogleAuth = false`
- `EnableGuestLogin = true`

Then sign in with **Guest Mode** on landing page.

### Database
- SQLite file: `aibabag.db`
- Startup flow:
  - Tries `Database.Migrate()`
  - Falls back to `Database.EnsureCreated()`
