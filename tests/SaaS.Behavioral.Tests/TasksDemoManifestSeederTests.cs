using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Tasks.Data;
using SaaS.Modules.Tasks.Data.DemoData;
using SaaS.Modules.Tasks.Data.Entities;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Behavioral.Tests;

public sealed class TasksDemoManifestSeederTests
{
    [Fact]
    public void Embedded_Tasks_Manifest_Loads_From_The_Fixed_Resource()
    {
        var manifest = new TasksDemoManifestCatalog().Load();

        Assert.Equal(4, manifest.Tasks.Count);
        Assert.All(manifest.Tasks, task => Assert.Contains(task.Status, new[] { "Todo", "InProgress", "Done" }));
    }

    [Fact]
    public async Task First_Repeat_And_Mutable_Reconciliation_Preserve_Unrelated_Rows()
    {
        await using var db = CreateContext();
        var catalog = new FixedTasksCatalog(new TasksDemoManifestCatalog().Load());
        var coreManifest = CreateCoreManifest(catalog.Load().Tasks.Select(task => task.TenantId));
        var unrelated = new TaskItemEntity
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Title = "Unrelated task",
            Status = "Todo",
            CreatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        db.TaskItems.Add(unrelated);
        await db.SaveChangesAsync();

        await CreateSeeder(db, catalog).SeedAsync(coreManifest, CancellationToken.None);
        await CreateSeeder(db, catalog).SeedAsync(coreManifest, CancellationToken.None);

        var changedTask = catalog.Load().Tasks[0] with
        {
            Title = "Changed manifest title",
            Description = "Changed manifest description",
            Status = "Done",
            UpdatedAtUtc = new DateTime(2026, 4, 5, 0, 0, 0, DateTimeKind.Utc)
        };
        var changedCatalog = new FixedTasksCatalog(new TasksDemoManifest([changedTask, .. catalog.Load().Tasks.Skip(1)]));
        await CreateSeeder(db, changedCatalog).SeedAsync(coreManifest, CancellationToken.None);

        var reconciled = await db.TaskItems.SingleAsync(task => task.Id == changedTask.Id);
        var preserved = await db.TaskItems.SingleAsync(task => task.Id == unrelated.Id);
        Assert.Equal(changedTask.Title, reconciled.Title);
        Assert.Equal(changedTask.Description, reconciled.Description);
        Assert.Equal(changedTask.Status, reconciled.Status);
        Assert.Equal(changedTask.UpdatedAtUtc, reconciled.UpdatedAtUtc);
        Assert.Equal(catalog.Load().Tasks[0].CreatedAtUtc, reconciled.CreatedAtUtc);
        Assert.Equal(unrelated.Title, preserved.Title);
        Assert.Equal(5, await db.TaskItems.CountAsync());
    }

    [Fact]
    public async Task Immutable_Conflict_Is_Detected_Before_Any_Task_Is_Added()
    {
        await using var db = CreateContext();
        var source = new TasksDemoManifestCatalog().Load().Tasks.Take(2).ToArray();
        var catalog = new FixedTasksCatalog(new TasksDemoManifest(source));
        var coreManifest = CreateCoreManifest(source.Select(task => task.TenantId));
        db.TaskItems.Add(new TaskItemEntity
        {
            Id = source[1].Id,
            TenantId = Guid.NewGuid(),
            Title = source[1].Title,
            Status = source[1].Status,
            CreatedAtUtc = source[1].CreatedAtUtc,
            UpdatedAtUtc = source[1].UpdatedAtUtc
        });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateSeeder(db, catalog).SeedAsync(coreManifest, CancellationToken.None));

        Assert.Equal(1, await db.TaskItems.CountAsync());
        Assert.Null(await db.TaskItems.FindAsync(source[0].Id));
    }

    [Fact]
    public async Task Missing_Or_Inactive_Tenant_Reference_Is_Rejected_Before_Persistence()
    {
        await using var db = CreateContext();
        var task = new TasksDemoManifestCatalog().Load().Tasks[0];
        var catalog = new FixedTasksCatalog(new TasksDemoManifest([task]));
        var inactiveCoreManifest = new PublishedDemoManifest([], [],
            [new PublishedDemoTenant(task.TenantId, "Inactive", "inactive-tenant", "Inactive", task.CreatedAtUtc, task.UpdatedAtUtc)], [], []);

        await Assert.ThrowsAsync<PublishedDemoManifestValidationException>(() => CreateSeeder(db, catalog).SeedAsync(inactiveCoreManifest, CancellationToken.None));
        await Assert.ThrowsAsync<PublishedDemoManifestValidationException>(() => CreateSeeder(db, catalog).SeedAsync(new PublishedDemoManifest([], [], [], [], []), CancellationToken.None));

        Assert.Empty(await db.TaskItems.ToListAsync());
    }

    private static TasksDemoManifestSeeder CreateSeeder(TasksDbContext dbContext, ITasksDemoManifestCatalog catalog) =>
        new(dbContext, catalog, new TasksDemoManifestValidator(catalog));

    private static PublishedDemoManifest CreateCoreManifest(IEnumerable<Guid> tenantIds) => new([], [], tenantIds.Distinct().Select((id, index) =>
        new PublishedDemoTenant(id, $"Tenant {index}", $"tenant-{index}", "Active", new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc))).ToArray(), [], []);

    private static TasksDbContext CreateContext() => new(
        new DbContextOptionsBuilder<TasksDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private sealed class FixedTasksCatalog(TasksDemoManifest manifest) : ITasksDemoManifestCatalog
    {
        public TasksDemoManifest Load() => manifest;
    }
}
