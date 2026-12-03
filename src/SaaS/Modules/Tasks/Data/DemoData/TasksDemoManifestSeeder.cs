using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Tasks.Data.Entities;
using SaaS.Shared.Configuration.DemoData;

namespace SaaS.Modules.Tasks.Data.DemoData;

/// <summary>Reconciles only the Tasks records declared by the validated Tasks manifest.</summary>
public sealed class TasksDemoManifestSeeder(
    TasksDbContext dbContext,
    ITasksDemoManifestCatalog tasksCatalog,
    TasksDemoManifestValidator validator) : IPublishedDemoManifestSeeder
{
    private TasksSeedPlan? seedPlan;

    public async Task PreflightAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        await validator.ValidateAsync(manifest, cancellationToken);
        var tasks = tasksCatalog.Load().Tasks;
        var taskIds = tasks.Select(task => task.Id).ToArray();
        var existingTasks = await dbContext.TaskItems
            .AsNoTracking()
            .Where(task => taskIds.Contains(task.Id))
            .ToListAsync(cancellationToken);

        ValidateImmutableOwnership(tasks, existingTasks);

        seedPlan = new TasksSeedPlan(manifest, tasks, existingTasks);
    }

    public async Task ApplyAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        var plan = GetPlan(manifest);

        var existingById = plan.ExistingTasks.ToDictionary(task => task.Id);
        foreach (var seed in plan.Tasks)
        {
            if (!existingById.TryGetValue(seed.Id, out var task))
            {
                dbContext.TaskItems.Add(Map(seed));
                continue;
            }

            task = ResolveTrackedTask(task);
            task.Title = seed.Title;
            task.Description = seed.Description;
            task.Status = seed.Status;
            task.UpdatedAtUtc = seed.UpdatedAtUtc;
        }

        if (dbContext.ChangeTracker.HasChanges())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task SeedAsync(PublishedDemoManifest manifest, CancellationToken cancellationToken)
    {
        await PreflightAsync(manifest, cancellationToken);
        await ApplyAsync(manifest, cancellationToken);
    }

    private TasksSeedPlan GetPlan(PublishedDemoManifest manifest) =>
        seedPlan is { } plan && ReferenceEquals(plan.Manifest, manifest)
            ? plan
            : throw new InvalidOperationException("The demo Tasks seed plan must be preflighted before it can be applied.");

    private TaskItemEntity ResolveTrackedTask(TaskItemEntity detachedTask) =>
        dbContext.TaskItems.Local.SingleOrDefault(task => task.Id == detachedTask.Id)
            ?? dbContext.Attach(detachedTask).Entity;

    private static void ValidateImmutableOwnership(
        IReadOnlyList<PublishedDemoTask> tasks,
        IReadOnlyList<TaskItemEntity> existingTasks)
    {
        var existingById = existingTasks.ToDictionary(task => task.Id);
        foreach (var seed in tasks)
        {
            if (existingById.TryGetValue(seed.Id, out var existing) &&
                (existing.TenantId != seed.TenantId || existing.CreatedAtUtc != seed.CreatedAtUtc))
            {
                throw new InvalidOperationException($"Demo task '{seed.Id}' has conflicting immutable ownership fields.");
            }
        }
    }

    private static TaskItemEntity Map(PublishedDemoTask source) => new()
    {
        Id = source.Id,
        TenantId = source.TenantId,
        Title = source.Title,
        Description = source.Description,
        Status = source.Status,
        CreatedAtUtc = source.CreatedAtUtc,
        UpdatedAtUtc = source.UpdatedAtUtc
    };

    private sealed record TasksSeedPlan(
        PublishedDemoManifest Manifest,
        IReadOnlyList<PublishedDemoTask> Tasks,
        IReadOnlyList<TaskItemEntity> ExistingTasks);
}
