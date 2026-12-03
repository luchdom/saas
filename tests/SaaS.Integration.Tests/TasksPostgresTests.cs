using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Auth;
using SaaS.Modules.Auth.Data;
using SaaS.Modules.Auth.Data.Entities;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.Data;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Configuration;
using SaaS.Shared.Constants;

namespace SaaS.Integration.Tests;

public sealed class TasksPostgresTests
{
    [Fact]
    public async Task Task_is_committed_and_only_readable_from_its_own_tenant()
    {
        var connectionString = await IntegrationPostgresFixture.PrepareDatabaseAsync("tasks");
        await using var factory = new TasksWebApplicationFactory(connectionString);
        var tenantA = await CreateTenantOwnerAsync(factory.Services, connectionString);
        var tenantB = await CreateTenantOwnerAsync(factory.Services, connectionString);
        using var clientA = CreateClient(factory, tenantA);
        using var clientB = CreateClient(factory, tenantB);

        const string titleA = "Prepare tenant A export";
        const string descriptionA = "Tenant A draft";
        const string titleB = "Review tenant B invoice";
        const string descriptionB = "Tenant B draft";
        var taskAId = await CreateTaskAsync(clientA, tenantA.TenantId, titleA, descriptionA);

        await using var database = new TasksDbContext(
            new DbContextOptionsBuilder<TasksDbContext>().UseNpgsql(connectionString).Options);
        var beforeReads = await ReadStoredTaskAsync(database, taskAId);
        Assert.Equal(tenantA.TenantId, beforeReads.TenantId);
        Assert.Equal(titleA, beforeReads.Title);
        Assert.Equal(descriptionA, beforeReads.Description);
        Assert.Equal(TaskItemStatus.Todo.ToString(), beforeReads.Status);

        var taskBId = await CreateTaskAsync(clientB, tenantB.TenantId, titleB, descriptionB);
        using var ownTaskForB = await clientB.GetAsync($"/api/tasks/{taskBId:D}");
        Assert.Equal(HttpStatusCode.OK, ownTaskForB.StatusCode);
        Assert.Equal(taskBId, await AssertTaskJsonAsync(ownTaskForB, tenantB.TenantId, titleB, descriptionB));

        using var foreignTaskForB = await clientB.GetAsync($"/api/tasks/{taskAId:D}");
        Assert.Equal(HttpStatusCode.NotFound, foreignTaskForB.StatusCode);

        using var ownTaskForA = await clientA.GetAsync($"/api/tasks/{taskAId:D}");
        Assert.Equal(HttpStatusCode.OK, ownTaskForA.StatusCode);
        Assert.Equal(taskAId, await AssertTaskJsonAsync(ownTaskForA, tenantA.TenantId, titleA, descriptionA));
        Assert.Equal(beforeReads, await ReadStoredTaskAsync(database, taskAId));
    }

    private static async Task<TenantOwner> CreateTenantOwnerAsync(IServiceProvider services, string connectionString)
    {
        await using var scope = services.CreateAsyncScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var tenants = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
        var memberships = scope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
        var tasks = scope.ServiceProvider.GetRequiredService<TasksDbContext>();

        var expectedConnection = new NpgsqlConnectionStringBuilder(connectionString);
        foreach (var database in new DbContext[] { auth, tenants, memberships, tasks })
        {
            Assert.True(database.Database.IsNpgsql(), $"{database.GetType().Name} must use PostgreSQL.");
            var actualConnection = new NpgsqlConnectionStringBuilder(database.Database.GetConnectionString());
            Assert.True(expectedConnection.EquivalentTo(actualConnection),
                $"{database.GetType().Name} must point to the disposable Tasks database.");
        }

        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString("N");
        var email = $"tasks-{userId}@example.test";
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AuthUserEntity>>();
        var created = await users.CreateAsync(new AuthUserEntity
        {
            Id = userId,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Status = AuthAccountStatus.Active,
            DisplayName = "Tasks integration user"
        });
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Code)));

        var now = DateTime.UtcNow;
        tenants.Tenants.Add(new TenantEntity
        {
            Id = tenantId,
            Name = "Tasks integration tenant",
            Slug = $"tasks-{tenantId:N}",
            Status = TenantStatus.Active.ToString(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await tenants.SaveChangesAsync();

        memberships.Memberships.Add(new MembershipEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Role = MembershipRole.Owner.ToString(),
            Status = MembershipStatus.Active.ToString(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await memberships.SaveChangesAsync();

        return new TenantOwner(tenantId, userId);
    }

    private static HttpClient CreateClient(TasksWebApplicationFactory factory, TenantOwner owner)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        client.DefaultRequestHeaders.Add(HeaderNames.TenantId, owner.TenantId.ToString("D"));
        client.DefaultRequestHeaders.Add(HeaderNames.DebugUserId, owner.UserId);
        client.DefaultRequestHeaders.Add(HeaderNames.DebugPlatformRole, PlatformRole.User.ToString());
        return client;
    }

    private static async Task<Guid> CreateTaskAsync(HttpClient client, Guid tenantId, string title, string description)
    {
        using var created = await client.PostAsJsonAsync("/api/tasks", new { title, description });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return await AssertTaskJsonAsync(created, tenantId, title, description);
    }

    private static async Task<Guid> AssertTaskJsonAsync(
        HttpResponseMessage response, Guid tenantId, string title, string description)
    {
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var task = json.RootElement;
        Assert.Equal(tenantId, task.GetProperty("tenantId").GetGuid());
        Assert.Equal(title, task.GetProperty("title").GetString());
        Assert.Equal(description, task.GetProperty("description").GetString());
        Assert.Equal(TaskItemStatus.Todo.ToString(), task.GetProperty("status").GetString());
        var id = task.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        return id;
    }

    private static Task<StoredTask> ReadStoredTaskAsync(TasksDbContext database, Guid taskId) =>
        database.TaskItems.AsNoTracking()
            .Where(task => task.Id == taskId)
            .Select(task => new StoredTask(
                task.Id, task.TenantId, task.Title, task.Description, task.Status, task.CreatedAtUtc, task.UpdatedAtUtc))
            .SingleAsync();

    private sealed record TenantOwner(Guid TenantId, string UserId);

    private sealed record StoredTask(
        Guid Id, Guid TenantId, string Title, string? Description, string Status, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);

    private sealed class TasksWebApplicationFactory(string connectionString) : WebApplicationFactory<Program>
    {
        protected override IHost CreateHost(IHostBuilder builder)
        {
            if (new[] { "POSTGRES_DB", "POSTGRES_USER", "POSTGRES_PASSWORD" }
                .Any(name => Environment.GetEnvironmentVariable(name) is not null))
            {
                throw new InvalidOperationException("Run Tasks integration through the repository's isolated PostgreSQL runner.");
            }

            // Program reads database and demo settings before the host is built.
            builder.UseEnvironment(Environments.Development)
                .ConfigureHostConfiguration(configuration =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = connectionString,
                        ["Application:ApplyMigrationsOnStartup"] = "false",
                        ["Application:SeedReferenceData"] = "false",
                        [DemoModeOptions.EnabledKey] = "false",
                        [DemoModeOptions.PasswordKey] = string.Empty,
                        ["Authentication:Issuer"] = "https://localhost/",
                        ["Tenancy:HeaderName"] = HeaderNames.TenantId,
                        ["Deployment:DataProtectionKeysPath"] = string.Empty,
                        ["Email:Provider"] = "Disabled",
                        ["POSTHOG_PROJECT_TOKEN"] = string.Empty,
                        ["POSTHOG_HOST"] = string.Empty
                    });
                });
            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider());
    }
}
