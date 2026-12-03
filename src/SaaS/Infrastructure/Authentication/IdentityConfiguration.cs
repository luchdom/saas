using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Auth.Services;

namespace SaaS.Infrastructure.Authentication;

public static class IdentityConfiguration
{
    public static IServiceCollection AddSaaSIdentity(this IServiceCollection services)
    {
        services.AddScoped<AuthClaimsService>();
        services.AddScoped<AuthCookieEvents>();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
                options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
                options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
            })
            .AddIdentityCookies();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-saas-auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.EventsType = typeof(AuthCookieEvents);
        });

        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.FromMinutes(5));

        services.Configure<PasswordHasherOptions>(options =>
        {
            options.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
            options.IterationCount = 100_000;
        });

        return services;
    }

    public static IdentityBuilder AddSaaSIdentityStores(this IServiceCollection services)
    {
        return services.AddIdentityCore<AuthUserEntity>(options =>
            {
                options.ClaimsIdentity.UserIdClaimType = OpenIddictConstants.Claims.Subject;
                options.ClaimsIdentity.UserNameClaimType = OpenIddictConstants.Claims.Name;
                options.ClaimsIdentity.EmailClaimType = OpenIddictConstants.Claims.Email;
                options.ClaimsIdentity.RoleClaimType = OpenIddictConstants.Claims.Role;

                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredUniqueChars = 4;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.SignIn.RequireConfirmedEmail = true;
                options.SignIn.RequireConfirmedPhoneNumber = false;
            })
            .AddRoles<AuthRoleEntity>()
            .AddEntityFrameworkStores<Modules.Auth.Data.AuthDbContext>()
            .AddSignInManager<AuthSignInManager>()
            .AddClaimsPrincipalFactory<AuthUserClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();
    }
}
