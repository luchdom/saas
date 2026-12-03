using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tasks.GetTask;

public sealed class GetTaskHandler(
    ITaskItemRepository repository,
    ITenantAccessService tenantAccessService) : IRequestHandler<GetTaskQuery, Result<TaskItem>>
{
    public async Task<Result<TaskItem>> Handle(GetTaskQuery request, CancellationToken cancellationToken)
    {
        var tenantAccessResult = await tenantAccessService.GetRequiredAsync(TenantAccessRequirement.Read, cancellationToken);
        if (!tenantAccessResult.IsSuccess)
        {
            return tenantAccessResult.ToTaskItemResult();
        }

        var taskItem = await repository.GetByIdAsync(tenantAccessResult.Value.TenantId, request.Id, cancellationToken);
        if (taskItem is null)
        {
            return Result<TaskItem>.NotFound(TaskItemErrors.NotFound);
        }

        return Result<TaskItem>.Success(taskItem);
    }
}
