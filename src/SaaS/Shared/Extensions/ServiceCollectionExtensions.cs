using System.Threading.RateLimiting;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.RateLimiting;
using OpenIddict.Abstractions;
using SaaS.Infrastructure.Authentication;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Audit.Data.Repositories;
using SaaS.Modules.Audit.Services;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.DemoData;
using SaaS.Modules.Auth.Data.Repositories;
using SaaS.Modules.Auth.Services;
using SaaS.Modules.Billing;
using SaaS.Modules.Billing.Data;
using SaaS.Modules.Billing.Data.DemoData;
using SaaS.Modules.Billing.Data.Repositories;
using SaaS.Modules.Catalog;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Catalog.Data.DemoData;
using SaaS.Modules.Catalog.Data.Repositories;
using SaaS.Modules.Customers;
using SaaS.Modules.Customers.Data;
using SaaS.Modules.Customers.Data.DemoData;
using SaaS.Modules.Customers.Data.Repositories;
using SaaS.Modules.Memberships;
using SaaS.Modules.Orders;
using SaaS.Modules.Orders.Data;
using SaaS.Modules.Orders.Data.Repositories;
using SaaS.Modules.Orders.Services;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.DemoData;
using SaaS.Modules.Memberships.Data.Repositories;
using SaaS.Modules.Memberships.Services;
using SaaS.Modules.Staff;
using SaaS.Modules.Staff.Data;
using SaaS.Modules.Staff.Data.DemoData;
using SaaS.Modules.Staff.Data.Repositories;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.DemoData;
using SaaS.Modules.Tenants.Data.Repositories;
using SaaS.Modules.Tenants.ProvisionPosShop;
using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.Data;
using SaaS.Modules.Tasks.Data.DemoData;
using SaaS.Modules.Tasks.Data.Repositories;
using SaaS.Shared.Configuration;
using SaaS.Shared.Configuration.DemoData;
using SaaS.Shared.Constants;
using SaaS.Shared.Exceptions;
using System.Net;

namespace SaaS.Shared.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSaaSDeployment(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var deployment = configuration.GetSection(DeploymentOptions.SectionName).Get<DeploymentOptions>()
            ?? new DeploymentOptions();

        services.AddOptions<DeploymentOptions>()
            .Bind(configuration.GetSection(DeploymentOptions.SectionName))
            .Validate(options => string.IsNullOrWhiteSpace(options.TrustedProxyAddress) ||
                    IPAddress.TryParse(options.TrustedProxyAddress, out _),
                "Deployment:TrustedProxyAddress must be one IP address when provided.")
            .ValidateOnStart();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                ForwardedHeaders.XForwardedHost |
                ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            if (IPAddress.TryParse(deployment.TrustedProxyAddress, out var trustedProxy))
            {
                options.KnownProxies.Add(trustedProxy);
            }
        });

        var dataProtection = services.AddDataProtection()
            .SetApplicationName("saas-pos");
        if (!string.IsNullOrWhiteSpace(deployment.DataProtectionKeysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(deployment.DataProtectionKeysPath));
        }

        return services;
    }

    public static IServiceCollection AddSaaSOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.DefaultConnection),
                "ConnectionStrings:DefaultConnection is required.")
            .ValidateOnStart();

        services.AddOptions<ApplicationOptions>()
            .Bind(configuration.GetSection(ApplicationOptions.SectionName))
            .ValidateOnStart();

        var demoModeValue = configuration[DemoModeOptions.EnabledKey];
        services.AddOptions<DemoModeOptions>()
            .Configure(options =>
            {
                options.Enabled = bool.TryParse(demoModeValue, out var enabled) && enabled;
                options.Password = configuration[DemoModeOptions.PasswordKey] ?? string.Empty;
                options.LocalAutofillEnabled = configuration[DemoModeOptions.LocalAutofillKey] == "true";
            })
            .Validate(_options =>
                    string.IsNullOrWhiteSpace(demoModeValue) || bool.TryParse(demoModeValue, out var _),
                $"{DemoModeOptions.EnabledKey} must be true or false when provided.")
            .Validate(options => !options.Enabled || DemoModeOptions.HasValidPassword(options.Password),
                $"{DemoModeOptions.PasswordKey} must satisfy the Identity password policy when demo mode is enabled.")
            .ValidateOnStart();

        services.AddOptions<AuthenticationOptions>()
            .Bind(configuration.GetSection(AuthenticationOptions.SectionName))
            .Validate(options => AuthenticationOptions.HasValidIssuer(options.Issuer),
                "Authentication:Issuer must be an absolute HTTP(S) URI without user information, query, or fragment.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.WebClientId),
                "Authentication:WebClientId is required.")
            .Validate(options => AuthenticationOptions.HasValidWebClientPublicUri(options.WebClientPublicUri),
                "Authentication:WebClientPublicUri must be an absolute HTTP(S) URI without user information, query, or fragment.")
            .Validate(options => options.WebClientRedirectUris.Length > 0,
                "Authentication:WebClientRedirectUris must contain at least one URI.")
            .Validate(options => options.WebClientPostLogoutRedirectUris is { Length: > 0 } &&
                                 options.WebClientPostLogoutRedirectUris.All(AuthenticationOptions.HasValidWebClientPostLogoutRedirectUri),
                "Authentication:WebClientPostLogoutRedirectUris must contain only absolute HTTP(S) URIs without user information, query, or fragment.")
            .Validate(options => options.VerificationEmailResendCooldownSeconds is >= 1 and <= 86400,
                "Authentication:VerificationEmailResendCooldownSeconds must be between 1 and 86400.")
            .Validate(options => options.VerificationEmailDeliveryPollMilliseconds is >= 100 and <= 60000,
                "Authentication:VerificationEmailDeliveryPollMilliseconds must be between 100 and 60000.")
            .Validate(options => options.VerificationEmailDeliveryRetrySeconds is >= 1 and <= 86400,
                "Authentication:VerificationEmailDeliveryRetrySeconds must be between 1 and 86400.")
            .Validate(options => options.AssistedAccessMaximumMinutes is >= 1 and <= AuthenticationOptions.AssistedAccessHardMaximumMinutes,
                $"Authentication:AssistedAccessMaximumMinutes must be between 1 and {AuthenticationOptions.AssistedAccessHardMaximumMinutes}.")
            .Validate(options => options.AssistedAccessDefaultMinutes is >= 1 &&
                    options.AssistedAccessDefaultMinutes <= options.AssistedAccessMaximumMinutes,
                "Authentication:AssistedAccessDefaultMinutes must be positive and no greater than the configured maximum.")
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddSaaSApplication(this IServiceCollection services)
    {
        services.AddFastEndpoints();
        services.AddRazorPages(options =>
            options.Conventions.AddAreaPageRouteModelConvention("Identity", "/Account/Login", model =>
            {
                // Registration redirects here explicitly. Sign-in links use the page's canonical route.
                model.Selectors.Add(new SelectorModel
                {
                    AttributeRouteModel = new AttributeRouteModel
                    {
                        Template = "/Account/Verify",
                        SuppressLinkGeneration = true
                    }
                });
            }));
        services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<Program>());
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPublishedDemoManifestLoader, EmbeddedPublishedDemoManifestLoader>();
        services.AddSingleton<IPublishedDemoProfileCatalog, PublishedDemoProfileCatalog>();
        services.AddSingleton<ITasksDemoManifestCatalog, TasksDemoManifestCatalog>();
        services.AddSingleton<ICatalogDemoManifestCatalog, CatalogDemoManifestCatalog>();
        services.AddSingleton<ICustomersDemoManifestCatalog, CustomersDemoManifestCatalog>();
        services.AddSingleton<StaffDemoManifestCatalog>();
        services.AddSingleton<TasksDemoManifestValidator>();
        services.AddSingleton<IPublishedDemoManifestValidator>(provider =>
            provider.GetRequiredService<TasksDemoManifestValidator>());
        services.AddSingleton<CatalogDemoManifestValidator>();
        services.AddSingleton<IPublishedDemoManifestValidator>(provider =>
            provider.GetRequiredService<CatalogDemoManifestValidator>());
        services.AddSingleton<CustomersDemoManifestValidator>();
        services.AddSingleton<IPublishedDemoManifestValidator>(provider =>
            provider.GetRequiredService<CustomersDemoManifestValidator>());
        services.AddSingleton<StaffDemoManifestValidator>();
        services.AddSingleton<IPublishedDemoManifestValidator>(provider =>
            provider.GetRequiredService<StaffDemoManifestValidator>());
        services.AddScoped<IPublishedDemoSeedOrchestrator, PublishedDemoSeedOrchestrator>();
        services.AddScoped<IPublishedDemoManifestSeeder, AuthDemoManifestSeeder>();
        services.AddScoped<IPublishedDemoManifestSeeder, TenantsDemoManifestSeeder>();
        services.AddScoped<IPublishedDemoManifestSeeder, MembershipsDemoManifestSeeder>();
        services.AddScoped<IPublishedDemoManifestSeeder, BillingDemoManifestSeeder>();
        services.AddScoped<IPublishedDemoManifestSeeder, TasksDemoManifestSeeder>();
        services.AddScoped<IPublishedDemoManifestSeeder, CatalogDemoManifestSeeder>();
        services.AddScoped<IPublishedDemoManifestSeeder, CustomersDemoManifestSeeder>();
        services.AddScoped<IPublishedDemoManifestSeeder, StaffDemoManifestSeeder>();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AccountRateLimitPolicyNames.Registration, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = 10,
                        QueueLimit = 0,
                        Window = TimeSpan.FromMinutes(1)
                    }));
            options.AddPolicy(AccountRateLimitPolicyNames.PasswordRecovery, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = 6,
                        QueueLimit = 0,
                        Window = TimeSpan.FromMinutes(1)
                    }));
        });
        services.AddScoped<CurrentUserAccessor>();
        services.AddScoped<ICurrentUserAccessor>(provider => provider.GetRequiredService<CurrentUserAccessor>());
        services.AddScoped<IPlatformAccessAccessor>(provider => provider.GetRequiredService<CurrentUserAccessor>());
        services.AddScoped<IAssistedAccessContextActivator>(provider => provider.GetRequiredService<CurrentUserAccessor>());
        services.AddSingleton<IPlatformAuthorizationService, PlatformAuthorizationService>();
        services.AddScoped<IAssistedAccessService, AssistedAccessService>();
        services.AddScoped<IAssistedAccessAuditAuthorizationService, AssistedAccessAuditAuthorizationService>();
        services.AddScoped<OpenIddictSeeder>();
        services.AddScoped<ICurrentTenantAccessor, CurrentTenantAccessor>();
        services.AddScoped<ITenantContextAccessor, HttpHeaderTenantContextAccessor>();
        services.AddScoped<ITenantAccessService, TenantAccessService>();
        services.AddScoped<ITenantContextResolver, TenantContextResolver>();
        services.AddSingleton<PasswordResetEmailDeliveryQueue>();
        services.AddHostedService<VerificationEmailDeliveryWorker>();
        services.AddHostedService<PasswordResetEmailDeliveryWorker>();

        services.AddSaaSIdentity();
        services.AddAuthentication(options =>
                options.DefaultAuthenticateScheme = "SaaS.DynamicAuthenticate")
            .AddPolicyScheme("SaaS.DynamicAuthenticate", null, options =>
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        ? "OpenIddict.Validation.AspNetCore"
                        : IdentityConstants.ApplicationScheme);
        services.AddAuthorization();

        return services;
    }

    public static IServiceCollection AddSaaSPersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringNames.DefaultConnection)
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

        services.AddDbContext<AuditDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Audit")));
        services.AddScoped<AuditEventWriter>();
        services.AddScoped<IAuditEventWriter>(provider => provider.GetRequiredService<AuditEventWriter>());
        services.AddScoped<IAssistedAccessAuditStore>(provider => provider.GetRequiredService<AuditEventWriter>());
        services.AddScoped<IAssistedAccessAuditHistoryStore>(provider => provider.GetRequiredService<AuditEventWriter>());

        services.AddDbContext<AuthDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Auth")));
        services.AddSaaSIdentityStores();
        services.AddScoped<AuthAccountReader>();
        services.AddScoped<IAuthAccountReader>(provider => provider.GetRequiredService<AuthAccountReader>());
        services.AddScoped<IMembershipAccountReader>(provider => provider.GetRequiredService<AuthAccountReader>());

        services.AddDbContext<TasksDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Tasks")));

        services.AddDbContext<CatalogDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Catalog")));

        services.AddDbContext<BillingDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Billing")));

        services.AddDbContext<TenantsDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Tenants")));

        services.AddDbContext<MembershipsDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Memberships")));

        services.AddDbContext<CustomersDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Customers")));

        services.AddDbContext<OrdersDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Orders")));

        services.AddDbContext<StaffDbContext>(options =>
            options.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Staff")));

        services.AddScoped<ITaskItemRepository, TaskItemRepository>();
        services.AddScoped<ITaskItemDeletionRepository, TaskItemRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<CatalogManagementAccess>();
        services.AddScoped<CatalogMutationAuthorization>();
        services.AddScoped<ICatalogManagementRepository, CatalogManagementRepository>();
        services.AddScoped<PeopleDirectoryAccess>();
        services.AddScoped<CustomerRepository>();
        services.AddScoped<ICustomerRepository>(provider => provider.GetRequiredService<CustomerRepository>());
        services.AddScoped<ICustomerPickerReader>(provider => provider.GetRequiredService<CustomerRepository>());
        services.AddScoped<StaffRepository>();
        services.AddScoped<IStaffRepository>(provider => provider.GetRequiredService<StaffRepository>());
        services.AddScoped<IStaffPickerReader>(provider => provider.GetRequiredService<StaffRepository>());
        services.AddScoped<ISaleRegisterRepository, SaleRegisterRepository>();
        services.AddScoped<SalePeopleReader>();
        services.AddScoped<SalePricing>();
        services.AddScoped<SaleDraftEditor>();
        services.AddScoped<IMembershipAuthorityReader, MembershipRepository>();
        services.AddScoped<TenantRepository>();
        services.AddScoped<ITenantRepository>(provider => provider.GetRequiredService<TenantRepository>());
        services.AddScoped<IMembershipTenantReader>(provider => provider.GetRequiredService<TenantRepository>());
        services.AddScoped<IPosShopReader, PosShopReader>();
        services.AddScoped<IPosShopProvisioner, PosShopProvisioner>();
        services.AddScoped<IInitialOwnerMembershipWriter, InitialOwnerMembershipWriter>();
        services.AddScoped<IMembershipRepository, MembershipRepository>();
        services.AddScoped<MembershipMutationContextService>();
        services.AddScoped<ITenantSubscriptionRepository, TenantSubscriptionRepository>();
        services.AddOptions<TenancyOptions>()
            .Bind(configuration.GetSection(TenancyOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.HeaderName),
                "Tenancy:HeaderName is required.")
            .ValidateOnStart();

        var authOptions = configuration.GetSection(AuthenticationOptions.SectionName).Get<AuthenticationOptions>()
            ?? new AuthenticationOptions();

        services.AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore()
                    .UseDbContext<AuthDbContext>();
            })
            .AddServer(options =>
            {
                options.SetIssuer(new Uri(authOptions.Issuer));
                options.SetAuthorizationEndpointUris("/connect/authorize");
                options.SetTokenEndpointUris("/connect/token");
                options.SetEndSessionEndpointUris("/connect/logout");
                options.AllowAuthorizationCodeFlow();
                options.AllowRefreshTokenFlow();
                options.RequireProofKeyForCodeExchange();
                options.RegisterScopes(
                    OpenIddictConstants.Scopes.Email,
                    OpenIddictConstants.Scopes.OfflineAccess,
                    OpenIddictConstants.Scopes.OpenId,
                    OpenIddictConstants.Scopes.Profile,
                    OpenIddictScopeNames.Tasks,
                    OpenIddictScopeNames.Tenant);

                var isDevelopment = environment.IsDevelopment();
                if (isDevelopment)
                {
                    options.AddDevelopmentEncryptionCertificate()
                        .AddDevelopmentSigningCertificate();
                }
                else
                {
                    options.AddEncryptionCertificate(OpenIddictCertificateLoader.LoadRequired(
                            authOptions.EncryptionCertificate,
                            "Authentication:EncryptionCertificate",
                            environment,
                            OpenIddictCertificatePurpose.Encryption))
                        .AddSigningCertificate(OpenIddictCertificateLoader.LoadRequired(
                            authOptions.SigningCertificate,
                            "Authentication:SigningCertificate",
                            environment,
                            OpenIddictCertificatePurpose.Signing));
                }

                var aspNetCore = options.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough();
                if (isDevelopment)
                {
                    aspNetCore.DisableTransportSecurityRequirement();
                }
            })
            .AddValidation(options =>
            {
                options.SetIssuer(new Uri(authOptions.Issuer));
                options.AddAudiences("saas-api");
                options.UseLocalServer();
                options.UseAspNetCore();
            });

        return services;
    }

    public static IServiceCollection AddSaaSHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddDbContextCheck<AuditDbContext>("audit-db", tags: ["ready"])
            .AddDbContextCheck<AuthDbContext>("auth-db", tags: ["ready"])
            .AddDbContextCheck<BillingDbContext>("billing-db", tags: ["ready"])
            .AddDbContextCheck<TasksDbContext>("tasks-db", tags: ["ready"])
            .AddDbContextCheck<CatalogDbContext>("catalog-db", tags: ["ready"])
            .AddDbContextCheck<OrdersDbContext>("orders-db", tags: ["ready"])
            .AddDbContextCheck<TenantsDbContext>("tenants-db", tags: ["ready"])
            .AddDbContextCheck<MembershipsDbContext>("memberships-db", tags: ["ready"]);

        return services;
    }
}
