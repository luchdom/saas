using SaaS.Modules.Tasks.Data.Entities;

namespace SaaS.Modules.Tasks.Data.Mappers;

public static class TaskItemDataMapper
{
    public static TaskItem ToModel(TaskItemEntity entity)
    {
        return new TaskItem(
            entity.Id,
            entity.TenantId,
            entity.Title,
            entity.Description,
            Enum.TryParse<TaskItemStatus>(entity.Status, true, out var status) ? status : TaskItemStatus.Todo,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc);
    }

    public static TaskItemEntity ToEntity(TaskItem taskItem)
    {
        return new TaskItemEntity
        {
            Id = taskItem.Id,
            TenantId = taskItem.TenantId,
            Title = taskItem.Title,
            Description = taskItem.Description,
            Status = taskItem.Status.ToString(),
            CreatedAtUtc = taskItem.CreatedAtUtc,
            UpdatedAtUtc = taskItem.UpdatedAtUtc
        };
    }
}
