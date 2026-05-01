using AiBabaG.Data;
using AiBabaG.Models;
using AiBabaG.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=aibaba.db";

builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(connectionString));

builder.Services.Configure<AiBabaOptions>(builder.Configuration.GetSection("AiBaba"));

builder.Services.AddSingleton<IAstroEngine, AstroEngine>();
builder.Services.AddSingleton<IInsightEngine, InsightEngine>();
builder.Services.AddSingleton<TemplateAiBabaService>();

builder.Services.AddHttpClient();
builder.Services.AddHttpClient<LlmAiBabaService>();
builder.Services.AddSingleton<IFamousPeopleService, WikipediaFamousPeopleService>();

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

builder.Services.AddResponseCompression();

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
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
