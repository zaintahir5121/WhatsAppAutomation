using AIBabaG.Web.Data;
using AIBabaG.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<GoogleAuthOptions>(builder.Configuration.GetSection("Authentication:Google"));
builder.Services.Configure<DevModeOptions>(builder.Configuration.GetSection("Authentication:DevMode"));
builder.Services.Configure<ApiOptions>(builder.Configuration.GetSection("Apis"));

var googleOptions = builder.Configuration.GetSection("Authentication:Google").Get<GoogleAuthOptions>() ?? new GoogleAuthOptions();

var authBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/auth/login";
    options.LogoutPath = "/auth/logout";
});

if (googleOptions.EnableGoogleAuth &&
    !string.IsNullOrWhiteSpace(googleOptions.ClientId) &&
    !string.IsNullOrWhiteSpace(googleOptions.ClientSecret))
{
    authBuilder.AddGoogle(GoogleDefaults.AuthenticationScheme, options =>
    {
        options.ClientId = googleOptions.ClientId;
        options.ClientSecret = googleOptions.ClientSecret;
        options.CallbackPath = "/signin-google";
        options.SaveTokens = true;
    });
}

builder.Services.AddAuthorization();

builder.Services.AddScoped<ICosmicProfileService, CosmicProfileService>();
builder.Services.AddScoped<ILocationService, LocationService>();
builder.Services.AddScoped<IFamousPersonalityService, FamousPersonalityService>();
builder.Services.AddScoped<IHuggingFaceService, HuggingFaceService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.Migrate();
    }
    catch
    {
        db.Database.EnsureCreated();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapControllers();

app.Run();
