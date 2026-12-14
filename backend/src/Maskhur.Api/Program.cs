// using System.Text.Json.Serialization;
// using System.Threading.RateLimiting;
// using Maskhur.Api.Common;
// using Maskhur.Api.Config;
// using Maskhur.Api.Data;
// using Maskhur.Api.Middleware;
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.EntityFrameworkCore;
// using Serilog;

// var builder = WebApplication.CreateBuilder(args);

// builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

// // ---- Settings ----
// builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.Section));
// builder.Services.Configure<OtpSettings>(builder.Configuration.GetSection(OtpSettings.Section));
// builder.Services.Configure<SecuritySettings>(builder.Configuration.GetSection(SecuritySettings.Section));
// builder.Services.Configure<LoyaltyRuntimeSettings>(builder.Configuration.GetSection(LoyaltyRuntimeSettings.Section));
// builder.Services.Configure<TwilioSettings>(builder.Configuration.GetSection(TwilioSettings.Section));
// builder.Services.Configure<SetupSettings>(builder.Configuration.GetSection(SetupSettings.Section));
// builder.Services.AddHttpClient();

// // ---- Database ----
// // Database:Provider = "SqlServer" (default) or "Postgres" (Neon, Supabase, Timescale...).
// // Postgres: DateTime values are plain UTC timestamps, exactly like they are on SQL Server.
// AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
// AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);
// var dbProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
// var dbConn = builder.Configuration.GetConnectionString("DefaultConnection");
// builder.Services.AddDbContext<AppDbContext>(o =>
// {
//     if (dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
//         o.UseNpgsql(Maskhur.Api.Data.PostgresConnection.Normalize(dbConn));
//     else
//         o.UseSqlServer(dbConn);
// });

// // ---- MVC ----
// builder.Services.AddControllers()
//     .ConfigureApiBehaviorOptions(o =>
//     {
//         o.InvalidModelStateResponseFactory = ctx =>
//         {
//             var errors = ctx.ModelState
//                 .Where(e => e.Value?.Errors.Count > 0)
//                 .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());
//             return new BadRequestObjectResult(ApiResponse<object>.Fail("Validation failed.", errors));
//         };
//     })
//     .AddJsonOptions(o =>
//     {
//         o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
//         o.JsonSerializerOptions.Converters.Add(new Maskhur.Api.Helpers.UtcDateTimeConverter());
//         o.JsonSerializerOptions.Converters.Add(new Maskhur.Api.Helpers.UtcNullableDateTimeConverter());
//     });

// // ---- Cross-cutting ----
// builder.Services.AddHttpContextAccessor();
// builder.Services.AddMaskhurAuthentication(builder.Configuration);
// builder.Services.AddMaskhurSwagger();
// builder.Services.AddMaskhurModules();   // all services + helpers (Config/ServiceRegistration.cs)
// builder.Services.AddHealthChecks();

// builder.Services.AddCors(o => o.AddPolicy("Default", p => p
//     .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>())
//     .AllowAnyHeader().AllowAnyMethod()));

// builder.Services.AddRateLimiter(o =>
// {
//     o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
//     o.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
//         http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
//         _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
// });

// var app = builder.Build();

// Maskhur.Api.Modules.Uploads.Services.PublicUrl.Accessor = app.Services.GetRequiredService<IHttpContextAccessor>();
// app.UseSerilogRequestLogging();
// app.UseMiddleware<ExceptionMiddleware>();

// if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
// {
//     app.UseSwagger();
//     app.UseSwaggerUI();
// }

// // Behind Render / Vercel / any proxy the app sees plain http. Trust the proxy so https redirects and upload links use the real address.
// var fwd = new Microsoft.AspNetCore.Builder.ForwardedHeadersOptions
// {
//     ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
// };
// fwd.KnownNetworks.Clear(); fwd.KnownProxies.Clear();
// app.UseForwardedHeaders(fwd);
// if (!string.IsNullOrWhiteSpace(app.Configuration["Otp:StaticCode"]))
//     app.Logger.LogWarning("Otp:StaticCode is set: SMS is OFF and every phone gets the same code. Use for testing only.");
// // In development the portal, website and phone call plain http. A redirect to https breaks browser
// // preflight requests and phones that do not trust the dev certificate.
// if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
// // Uploaded pictures (offers, banners, logos) are served from the "uploads" folder next to the API.
// Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "uploads"));
// app.UseStaticFiles(new StaticFileOptions
// {
//     FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, "uploads")),
//     RequestPath = "/uploads",
//     OnPrepareResponse = ctx => ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=604800"
// });
// app.UseCors("Default");
// app.UseRateLimiter();
// app.UseAuthentication();
// app.UseAuthorization();
// app.MapControllers();
// app.MapHealthChecks("/health");

// if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
// {
//     using var scope = app.Services.CreateScope();
//     var heal = scope.ServiceProvider.GetRequiredService<AppDbContext>();
//     // No Migrations folder in the project (first deploy)? Create the tables straight from the models.
//     if (heal.Database.GetMigrations().Any()) await heal.Database.MigrateAsync();
//     else await heal.Database.EnsureCreatedAsync();
//     if (!dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
//         await Maskhur.Api.Data.SchemaSelfHeal.RunAsync(heal, app.Logger);
// }

// if (app.Configuration.GetValue<bool>("Seed:Enabled"))
//     await DbSeeder.SeedAsync(app.Services, app.Configuration);

// app.Run();

// public partial class Program { }


using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

// ---- Settings ----
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.Section));
builder.Services.Configure<OtpSettings>(builder.Configuration.GetSection(OtpSettings.Section));
builder.Services.Configure<SecuritySettings>(builder.Configuration.GetSection(SecuritySettings.Section));
builder.Services.Configure<LoyaltyRuntimeSettings>(builder.Configuration.GetSection(LoyaltyRuntimeSettings.Section));
builder.Services.Configure<TwilioSettings>(builder.Configuration.GetSection(TwilioSettings.Section));
builder.Services.Configure<SetupSettings>(builder.Configuration.GetSection(SetupSettings.Section));
builder.Services.AddHttpClient();

// ---- Database ----
// Database:Provider = "SqlServer" (default) or "Postgres" (Neon, Supabase, Timescale...).
// Postgres: DateTime values are plain UTC timestamps, exactly like they are on SQL Server.
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);
var dbProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var dbConn = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        o.UseNpgsql(Maskhur.Api.Data.PostgresConnection.Normalize(dbConn, builder.Configuration["Database:Password"]));
    else
        o.UseSqlServer(dbConn);
});

// ---- MVC ----
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o =>
    {
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());
            return new BadRequestObjectResult(ApiResponse<object>.Fail("Validation failed.", errors));
        };
    })
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.Converters.Add(new Maskhur.Api.Helpers.UtcDateTimeConverter());
        o.JsonSerializerOptions.Converters.Add(new Maskhur.Api.Helpers.UtcNullableDateTimeConverter());
    });

// ---- Cross-cutting ----
builder.Services.AddHttpContextAccessor();
builder.Services.AddMaskhurAuthentication(builder.Configuration);
builder.Services.AddMaskhurSwagger();
builder.Services.AddMaskhurModules();   // all services + helpers (Config/ServiceRegistration.cs)
builder.Services.AddHealthChecks();

builder.Services.AddCors(o => o.AddPolicy("Default", p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>())
    .AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

var app = builder.Build();

Maskhur.Api.Modules.Uploads.Services.PublicUrl.Accessor = app.Services.GetRequiredService<IHttpContextAccessor>();
app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Behind Render / Vercel / any proxy the app sees plain http. Trust the proxy so https redirects and upload links use the real address.
var fwd = new Microsoft.AspNetCore.Builder.ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
};
fwd.KnownNetworks.Clear(); fwd.KnownProxies.Clear();
app.UseForwardedHeaders(fwd);
if (!string.IsNullOrWhiteSpace(app.Configuration["Otp:StaticCode"]))
    app.Logger.LogWarning("Otp:StaticCode is set: SMS is OFF and every phone gets the same code. Use for testing only.");
// In development the portal, website and phone call plain http. A redirect to https breaks browser
// preflight requests and phones that do not trust the dev certificate.
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
// Uploaded pictures (offers, banners, logos) are served from the "uploads" folder next to the API.
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "uploads"));
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, "uploads")),
    RequestPath = "/uploads",
    OnPrepareResponse = ctx => ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=604800"
});
app.UseCors("Default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    using var scope = app.Services.CreateScope();
    var heal = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // No Migrations folder in the project (first deploy)? Create the tables straight from the models.
    if (heal.Database.GetMigrations().Any()) await heal.Database.MigrateAsync();
    else await heal.Database.EnsureCreatedAsync();
    if (!dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        await Maskhur.Api.Data.SchemaSelfHeal.RunAsync(heal, app.Logger);
    else
        await Maskhur.Api.Data.PostgresSchemaSync.RunAsync(heal, app.Logger);   // adds tables / columns a newer version needs
}

if (app.Configuration.GetValue<bool>("Seed:Enabled"))
    await DbSeeder.SeedAsync(app.Services, app.Configuration);

app.Run();

public partial class Program { }