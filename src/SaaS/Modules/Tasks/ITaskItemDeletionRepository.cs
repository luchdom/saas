namespace SaaS.Modules.Tasks;

public interface ITaskItemDeletionRepository
{
    Task<TaskItem?> DeleteAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken);
}
