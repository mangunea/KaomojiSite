using System.Threading.RateLimiting;
using KaomojiSite.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using AspNet.Security.OAuth.GitHub;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    // Every page in Pages/Admin requires the "Admin" policy by default,
    // so a new admin page can't be accidentally left public.
    options.Conventions.AuthorizeFolder("/Admin", "Admin");
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = GitHubAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.AccessDeniedPath = "/AccessDenied";
    options.Cookie.HttpOnly = true;                       // not readable by JavaScript
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // only sent over HTTPS
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
})
.AddGitHub(options =>
{
    // Placeholders keep the app starting when secrets aren't configured
    // (for example in tests); signing in simply fails at GitHub instead.
    options.ClientId = builder.Configuration["GitHub:ClientId"] ?? "not-configured";
    options.ClientSecret = builder.Configuration["GitHub:ClientSecret"] ?? "not-configured";
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(ctx => string.Equals(
            ctx.User.FindFirstValue(ClaimTypes.Name),          // the GitHub username
            builder.Configuration["Admin:GitHubLogin"],
            StringComparison.OrdinalIgnoreCase)));
});


var provider = builder.Configuration["Database:Provider"] ?? "Sqlite";
var connectionString = builder.Configuration.GetConnectionString("Default");

if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddDbContext<SqlServerAppDbContext>(options =>
        // Retries briefly on transient errors, such as a serverless database waking up.
        options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

    // All your pages ask for AppDbContext, so hand them the SQL Server one.
    builder.Services.AddScoped<AppDbContext>(sp => sp.GetRequiredService<SqlServerAppDbContext>());
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(connectionString));
}

// Keep the security keys in the database so restarts and new deployments
// don't invalidate forms and sign-in cookies.
builder.Services.AddDataProtection()
    .SetApplicationName("KaomojiSite")
    .PersistKeysToDbContext<AppDbContext>();

builder.Services.AddHealthChecks();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("submit", httpContext =>
    {
        // Only count form submissions. Viewing the page is never limited.
        if (!HttpMethods.IsPost(httpContext.Request.Method))
        {
            return RateLimitPartition.GetNoLimiter("not-a-post");
        }

        // One counter per visitor IP: 5 submissions per hour.
        return RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0
            });
    });
});

var app = builder.Build();

//seeded data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db,
        Path.Combine(app.Environment.ContentRootPath, "Data", "seed.json"));
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();
app.MapHealthChecks("/healthz");
app.Run();
// Lets the test project start the real app in memory (WebApplicationFactory<Program>).
public partial class Program { }