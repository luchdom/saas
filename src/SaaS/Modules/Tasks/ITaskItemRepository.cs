namespace SaaS.Modules.Tasks;

public interface ITaskItemRepository
{
    Task<IReadOnlyList<TaskItem>> ListAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<TaskItem?> GetByIdAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken);

    Task<TaskItem> AddAsync(TaskItem taskItem, CancellationToken cancellationToken);

    Task<TaskItem> UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken);
}
