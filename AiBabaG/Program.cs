using AiBabaG.Data;
using AiBabaG.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=aibaba.db";
builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(connectionString));

builder.Services.Configure<AiBabaOptions>(builder.Configuration.GetSection("AiBaba"));

builder.Services.AddSingleton<IAstroEngine, AstroEngine>();
builder.Services.AddSingleton<TemplateAiBabaService>();
builder.Services.AddSingleton<TemplateInsightGenerator>();

builder.Services.AddHttpClient();
builder.Services.AddHttpClient<LlmAiBabaService>();
builder.Services.AddHttpClient<LlmInsightGenerator>();
builder.Services.AddSingleton<IFamousPeopleService, WikipediaFamousPeopleService>();
builder.Services.AddSingleton<IGooglePeopleService, GooglePeopleService>();

builder.Services.AddScoped<IAiBabaService>(sp =>
{
    var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiBabaOptions>>().Value;
    var provider = (opts.Provider ?? "template").Trim().ToLowerInvariant();
    return provider switch
    {
        "ollama" or "openai-compatible" => sp.GetRequiredService<LlmAiBabaService>(),
        _ => sp.GetRequiredService<TemplateAiBabaService>()
    };
});

builder.Services.AddScoped<IInsightGenerator>(sp =>
{
    var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiBabaOptions>>().Value;
    var provider = (opts.Provider ?? "template").Trim().ToLowerInvariant();
    return provider switch
    {
        "ollama" or "openai-compatible" => sp.GetRequiredService<LlmInsightGenerator>(),
        _ => sp.GetRequiredService<TemplateInsightGenerator>()
    };
});

builder.Services.AddResponseCompression();

var googleClientId     = builder.Configuration["Authentication:Google:ClientId"]     ?? "";
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? "";
var googleConfigured   = !string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret);

var authBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    if (googleConfigured)
        options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.Cookie.Name = "aibaba_auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromDays(60);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/";
});

if (googleConfigured)
{
    authBuilder.AddGoogle(GoogleDefaults.AuthenticationScheme, options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.SaveTokens = true;
        options.CallbackPath = "/signin-google";
        // openid + email + profile give us name + email + picture.
        // The next two ask for the birthday and gender so we can skip the form.
        options.Scope.Add("https://www.googleapis.com/auth/user.birthday.read");
        options.Scope.Add("https://www.googleapis.com/auth/user.gender.read");

        options.ClaimActions.MapJsonKey("urn:google:picture", "picture", "url");
        options.ClaimActions.MapJsonKey("urn:google:locale", "locale");
    });
}

builder.Services.AddAuthorization();
builder.Services.AddSingleton(new AuthFlags(googleConfigured));
builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseResponseCompression();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
