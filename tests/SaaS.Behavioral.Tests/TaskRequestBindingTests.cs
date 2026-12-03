using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Memberships;
using SaaS.Modules.Memberships.Data;
using SaaS.Modules.Memberships.Data.Entities;
using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.CreateTask;
using SaaS.Modules.Tasks.GetTask;
using SaaS.Modules.Tenants;
using SaaS.Modules.Tenants.Data;
using SaaS.Modules.Tenants.Data.Entities;
using SaaS.Shared.Constants;

namespace SaaS.Behavioral.Tests;

public sealed class TaskRequestBindingTests
{
    [Fact]
    public async Task Request_records_bind_json_and_route_values_and_keep_title_validation()
    {
        const string userId = "task-binding-user";
        var tenantId = Guid.NewGuid();
        await using var factory = new AuthWebApplicationFactory(environmentName: "Development");
        using var client = factory.CreateHttpsClient();
        await SetUpTenantAsync(factory.Services, client, tenantId, userId);

        using var invalid = await client.PostAsJsonAsync("/api/tasks", new { description = "No title" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("title", await invalid.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        using var created = await client.PostAsJsonAsync("/api/tasks", new
        {
            title = "Check request binding",
            description = "Sent as JSON"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var task = Assert.IsType<CreateTaskResponse>(await created.Content.ReadFromJsonAsync<CreateTaskResponse>());
        Assert.Equal(tenantId, task.TenantId);
        Assert.Equal("Check request binding", task.Title);
        Assert.Equal("Sent as JSON", task.Description);

        using var read = await client.GetAsync($"/api/tasks/{task.Id:D}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(task.Id, (await read.Content.ReadFromJsonAsync<GetTaskResponse>())!.Id);
    }

    [Fact]
    public async Task Delete_returns_empty_no_content_and_preserves_denial_and_not_found()
    {
        var tenantId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var task = new TaskItem(Guid.NewGuid(), tenantId, "Task to delete", null, TaskItemStatus.Todo, now, now);
        var repository = new FakeDeletionRepository(task);
        await using var app = new AuthWebApplicationFactory(environmentName: "Development");
        await using var factory = app.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ITaskItemDeletionRepository>();
                services.AddSingleton<ITaskItemDeletionRepository>(repository);
            }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        await SetUpTenantAsync(factory.Services, client, tenantId, "task-delete-owner");
        var path = $"/api/tasks/{task.Id:D}";

        using var deniedRequest = new HttpRequestMessage(HttpMethod.Delete, path);
        deniedRequest.Headers.Add(HeaderNames.DebugUserId, "user-without-membership");
        using var denied = await client.SendAsync(deniedRequest);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(task, repository.Item);

        using var deleted = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty(await deleted.Content.ReadAsByteArrayAsync());
        Assert.Null(repository.Item);

        using var missing = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private static async Task SetUpTenantAsync(IServiceProvider services, HttpClient client, Guid tenantId, string userId)
    {
        var now = DateTime.UtcNow;
        await using var scope = services.CreateAsyncScope();
        var tenants = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
        var memberships = scope.ServiceProvider.GetRequiredService<MembershipsDbContext>();
        tenants.Tenants.Add(new TenantEntity
        {
            Id = tenantId,
            Name = "Task binding",
            Slug = "task-binding",
            Status = TenantStatus.Active.ToString(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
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
        await tenants.SaveChangesAsync();
        await memberships.SaveChangesAsync();

        client.DefaultRequestHeaders.Add(HeaderNames.TenantId, tenantId.ToString("D"));
        client.DefaultRequestHeaders.Add(HeaderNames.DebugUserId, userId);
        client.DefaultRequestHeaders.Add(HeaderNames.DebugPlatformRole, PlatformRole.User.ToString());
    }

    private sealed class FakeDeletionRepository(TaskItem task) : ITaskItemDeletionRepository
    {
        public TaskItem? Item { get; private set; } = task;

        public Task<TaskItem?> DeleteAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken)
        {
            if (Item is not { } item || item.TenantId != tenantId || item.Id != taskItemId)
            {
                return Task.FromResult<TaskItem?>(null);
            }

            Item = null;
            return Task.FromResult<TaskItem?>(item);
        }
    }
}
