using System.Globalization;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using StagePilot.Core.Accounts;
using StagePilot.Core.Applications;
using StagePilot.Infrastructure;
using StagePilot.Web.Api;
using StagePilot.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var dataDirectory = Path.GetFullPath(
    builder.Configuration["Storage:Directory"] ?? "App_Data", builder.Environment.ContentRootPath);

builder.Services.AddStagePilotInfrastructure(dataDirectory);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AccountService>();
builder.Services.AddSingleton<ApplicationService>();
builder.Services.AddSingleton<LocalClock>();
builder.Services.Configure<StagePilotOptions>(builder.Configuration.GetSection("StagePilot"));

// Les clés sont gardées avec les données : les sessions survivent au redémarrage du serveur.
builder.Services.AddDataProtection()
    .SetApplicationName("StagePilot")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDirectory, "keys")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/connexion";
        options.AccessDeniedPath = "/connexion";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Cookie.Name = "stagepilot.session";
        options.Cookie.SameSite = SameSiteMode.Lax;
    });
builder.Services.AddAuthorization();

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Applications");
    options.Conventions.AuthorizePage("/Dashboard");
});
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Limite les essais de mot de passe : 10 envois de formulaire par minute et par adresse IP.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Trop de tentatives. Réessayez dans une minute.", ct);
    };
    options.AddPolicy(RateLimits.Accounts, context => HttpMethods.IsPost(context.Request.Method)
        ? RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "inconnue",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) })
        : RateLimitPartition.GetNoLimiter("lecture"));
});

var french = new CultureInfo("fr-FR");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new(french);
    options.SupportedCultures = [french];
    options.SupportedUICultures = [french];
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/erreur");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/erreur", "?code={0}");
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapApplicationsApi();
app.MapGet("/sante", () => Results.Text("ok"));

if (app.Configuration.GetValue<bool>("StagePilot:DemoAccount"))
{
    await DemoData.SeedAsync(app.Services);
}

app.Run();
