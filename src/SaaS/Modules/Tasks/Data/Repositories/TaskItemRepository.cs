using Microsoft.EntityFrameworkCore;
using SaaS.Modules.Tasks.Data.Mappers;

namespace SaaS.Modules.Tasks.Data.Repositories;

public sealed class TaskItemRepository(TasksDbContext dbContext) : ITaskItemRepository, ITaskItemDeletionRepository
{
    public async Task<IReadOnlyList<TaskItem>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var entities = await dbContext.TaskItems
            .AsNoTracking()
            .Where(task => task.TenantId == tenantId)
            .OrderBy(task => task.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(TaskItemDataMapper.ToModel).ToList();
    }

    public async Task<TaskItem?> GetByIdAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.TaskItems
            .AsNoTracking()
            .SingleOrDefaultAsync(task => task.TenantId == tenantId && task.Id == taskItemId, cancellationToken);

        return entity is null ? null : TaskItemDataMapper.ToModel(entity);
    }

    public async Task<TaskItem> AddAsync(TaskItem taskItem, CancellationToken cancellationToken)
    {
        var entity = TaskItemDataMapper.ToEntity(taskItem);

        dbContext.TaskItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TaskItemDataMapper.ToModel(entity);
    }

    public async Task<TaskItem> UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken)
    {
        var entity = await dbContext.TaskItems
            .SingleAsync(existingTask => existingTask.TenantId == taskItem.TenantId && existingTask.Id == taskItem.Id, cancellationToken);

        entity.TenantId = taskItem.TenantId;
        entity.Title = taskItem.Title;
        entity.Description = taskItem.Description;
        entity.Status = taskItem.Status.ToString();
        entity.CreatedAtUtc = taskItem.CreatedAtUtc;
        entity.UpdatedAtUtc = taskItem.UpdatedAtUtc;

        await dbContext.SaveChangesAsync(cancellationToken);

        return TaskItemDataMapper.ToModel(entity);
    }

    public async Task<TaskItem?> DeleteAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.TaskItems
            .SingleOrDefaultAsync(task => task.TenantId == tenantId && task.Id == taskItemId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dbContext.TaskItems.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TaskItemDataMapper.ToModel(entity);
    }
}
