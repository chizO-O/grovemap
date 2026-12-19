
using System.Text;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using iMPrints.Api.Services;
using iMPrints.Infrastructure;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var verifyOnly = args.Contains("--verify-startup");
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--verify-startup").ToArray());
// No shared signing secret is distributed in source. Single-instance lab mode can start
// without setup; configure Jwt__Key or user secrets for stable sessions across restarts.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    builder.Configuration["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    if (!verifyOnly) Console.WriteLine("[iMPrints] Temporary per-process signing key. Sessions expire on API restart; configure a private Jwt__Key for deployment.");
}
else if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key must be a private key of at least 32 UTF-8 bytes.");

if (verifyOnly)
{
    builder.Logging.ClearProviders().AddSimpleConsole();
    builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
    builder.WebHost.UseUrls("http://127.0.0.1:0");
}

builder.Services.AddControllers(options => options.Filters.Add<iMPrints.Api.Filters.TenantSessionFilter>());
builder.Services.AddOpenApi();

// Cloud-first: the cloud is the source of truth; LocalDB is used only while offline.
var cloudFirst = builder.Configuration.GetValue("Sync:CloudFirst", true);
var endpoints = new CloudEndpoints
{
    PlatformCloud = builder.Configuration.GetConnectionString("PlatformCloud") ?? string.Empty,
    PlatformLocal = builder.Configuration.GetConnectionString("PlatformLocal") ?? string.Empty,
    TenantACloud = builder.Configuration.GetConnectionString("TenantACloud") ?? string.Empty,
    TenantALocal = builder.Configuration.GetConnectionString("TenantALocal") ?? string.Empty,
    CloudFirst = cloudFirst,
    ProbeTimeoutSeconds = builder.Configuration.GetValue("Sync:ProbeTimeoutSeconds", 3),
    ProbeCacheSeconds = builder.Configuration.GetValue("Sync:ProbeCacheSeconds", 30)
};

var cloudReachable = !verifyOnly && endpoints.CloudFirst &&
                     await SqlConnectivity.CanConnectAsync(endpoints.PlatformCloud,
                         endpoints.ProbeTimeoutSeconds);

var tenantAConnectionString = cloudReachable
    ? endpoints.TenantACloud
    : endpoints.TenantALocal;

if (string.IsNullOrWhiteSpace(tenantAConnectionString))
    throw new InvalidOperationException(
        "Neither the cloud nor the local Tenant A connection string is configured.");

// Registers Platform + tenant routing, health worker and offline sync services.
builder.Services.AddInfrastructure(builder.Configuration, cloudReachable, !verifyOnly);
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuditService>();

if (!cloudReachable && !verifyOnly)
    Console.WriteLine(PlatformStoreAuthority.UsesCloud(endpoints)
        ? "[iMPrints] Cloud unreachable - local copy. Platform policy and billing writes are paused."
        : "[iMPrints] Local platform authority - policy and billing features are available locally.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            RoleClaimType = "role",
            NameClaimType = "username"
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    // Only the public login endpoint is throttled. Do not limit ordinary CRM CRUD or lab seeds.
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        bool login = HttpMethods.IsPost(context.Request.Method) &&
            string.Equals(context.Request.Path.Value?.TrimEnd('/'), "/api/auth/login", StringComparison.OrdinalIgnoreCase);
        if (!login) return RateLimitPartition.GetNoLimiter("other");
        // Do not trust arbitrary forwarded-for headers to define the partition.
        string ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter("login:" + ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
        });
    });
    options.OnRejected = async (context, token) =>
    {
        await context.HttpContext.Response.WriteAsJsonAsync(new { message = "Too many login attempts. Wait up to one minute before trying again." }, token);
    };
});

var app = builder.Build();
app.UseMiddleware<ApiExceptionHandlingMiddleware>();

if (!verifyOnly)
{
    // The local databases are the offline fallback, so their schemas are always kept current.
    await DbSeeder.EnsureLocalSchemasAsync(app.Configuration);

    // Apply migrations and seed the selected (cloud-first) Platform and Tenant A databases.
    await DbSeeder.SeedAsync(app.Services, tenantAConnectionString);

    // While online, copy the current cloud identities into LocalDB so a later offline start can log in.
    if (cloudReachable)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var replication = scope.ServiceProvider.GetRequiredService<IIdentityReplicationService>();
            var replicated = await replication.ReplicateAllAsync();
            Console.WriteLine(
                $"[iMPrints] Offline identity cache refreshed: platform users {replicated.PlatformUsers}, " +
                $"tenant users {replicated.TenantUsers}, tenants {replicated.TenantsProcessed}.");
            foreach (var note in replicated.Notes)
                Console.WriteLine("[iMPrints] Identity replication note: " + note);
        }
        catch (Exception ex)
        {
            Console.WriteLine("[iMPrints] Identity replication failed at startup: " + ex.Message);
        }
    }
}
else
{
    // Offline smoke test. Do not admit credentials or execute database-backed actions.
    app.Use(async (context, next) =>
    {
        if (context.Request.Path != "/health" && (context.Request.Path != "/api/dashboard" || context.Request.Headers.ContainsKey("Authorization")))
        { context.Response.StatusCode = 404; return; }
        await next();
    });
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// The browser URL is only a status page; the real UI is the WinForms desktop app.
app.MapGet("/", () => Results.Content(
    @"<!doctype html><html lang=""en""><head><meta charset=""utf-8""><title>iMPrints CRM API</title></head>" +
    @"<body style=""font-family:Segoe UI,Arial,sans-serif;margin:40px"">" +
    @"<h1>iMPrints CRM API is running</h1>" +
    @"<p>This URL is the <strong>backend API</strong> for the iMPrints WinForms desktop application. " +
    @"Open <code>iMPrints.sln</code> and run <code>iMPrints.WinForms</code> to use the CRM UI.</p>" +
    @"<ul><li><a href=""/health"">/health</a> - service status</li>" +
    @"<li><code>/api/auth/login</code> - login endpoint used by the desktop app</li>" +
    @"<li><code>/api/dashboard</code> - BI Command Center data (requires a Bearer token)</li></ul>" +
    @"</body></html>", "text/html"));

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "iMPrints.Api",
    utc = DateTime.UtcNow
}));

if (verifyOnly)
{
    try { await app.StartAsync(); }
    catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; return; }
    try
    {
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        using var health = await http.GetAsync("/health");
        health.EnsureSuccessStatusCode();
        using var dashboard = await http.GetAsync("/api/dashboard");
        if (dashboard.StatusCode != System.Net.HttpStatusCode.Unauthorized) throw new InvalidOperationException("Expected authentication challenge.");
        Console.WriteLine("PASS API startup, health 200 and dashboard 401");
    }
    finally { await app.StopAsync(); }
}
else await app.RunAsync();
