using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tasks.CompleteTask;

public sealed class CompleteTaskHandler(
    ITaskItemRepository repository,
    ITenantAccessService tenantAccessService) : IRequestHandler<CompleteTaskCommand, Result<TaskItem>>
{
    public async Task<Result<TaskItem>> Handle(CompleteTaskCommand request, CancellationToken cancellationToken)
    {
        var tenantAccessResult = await tenantAccessService.GetRequiredAsync(TenantAccessRequirement.Write, cancellationToken);
        if (!tenantAccessResult.IsSuccess)
        {
            return tenantAccessResult.ToTaskItemResult();
        }

        var existingTask = await repository.GetByIdAsync(tenantAccessResult.Value.TenantId, request.Id, cancellationToken);
        if (existingTask is null)
        {
            return Result<TaskItem>.NotFound(TaskItemErrors.NotFound);
        }

        if (existingTask.Status == TaskItemStatus.Done)
        {
            return Result<TaskItem>.Conflict(TaskItemErrors.AlreadyCompleted);
        }

        var updatedTask = existingTask with
        {
            Status = TaskItemStatus.Done,
            UpdatedAtUtc = DateTime.UtcNow
        };

        var savedTask = await repository.UpdateAsync(updatedTask, cancellationToken);
        return Result<TaskItem>.Success(savedTask);
    }
}
