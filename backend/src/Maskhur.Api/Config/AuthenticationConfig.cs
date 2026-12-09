using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Config;

public static class AuthenticationConfig
{
    public static IServiceCollection AddMaskhurAuthentication(this IServiceCollection services, IConfiguration config)
    {
        var jwt = config.GetSection(JwtSettings.Section).Get<JwtSettings>()
                  ?? throw new InvalidOperationException("Missing 'Jwt' configuration section.");
        if (jwt.Key.Length < 32)
            throw new InvalidOperationException("Jwt:Key must be at least 32 characters. Use dotnet user-secrets.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = JwtHelper.BuildValidationParameters(jwt);
                options.Events = new JwtBearerEvents
                {
                    // A token for a person who no longer exists (for example after the database was recreated) is rejected,
                    // so the app asks them to sign in again instead of failing deep inside a save.
                    OnTokenValidated = async ctx =>
                    {
                        var kind = ctx.Principal?.FindFirst(ClaimNames.TokenType)?.Value;
                        if (kind is not ("staff" or "member")) return;
                        if (!Guid.TryParse(ctx.Principal?.FindFirst(ClaimNames.Sub)?.Value, out var id)) { ctx.Fail("Invalid token."); return; }
                        var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                        var exists = kind == "staff" ? await db.StaffUsers.AsNoTracking().AnyAsync(u => u.Id == id) : await db.Members.AsNoTracking().AnyAsync(m => m.Id == id);
                        if (!exists) ctx.Fail("Please sign in again.");
                    },
                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse();
                        ctx.Response.StatusCode = 401;
                        await ctx.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("Authentication required."));
                    },
                    OnForbidden = async ctx =>
                    {
                        ctx.Response.StatusCode = 403;
                        await ctx.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("You do not have access to this resource."));
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.Member, p => p.RequireAuthenticatedUser().RequireClaim(ClaimNames.TokenType, "member"));
            options.AddPolicy(Policies.Staff, p => p.RequireAuthenticatedUser().RequireClaim(ClaimNames.TokenType, "staff"));
        });

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
        return services;
    }
}
