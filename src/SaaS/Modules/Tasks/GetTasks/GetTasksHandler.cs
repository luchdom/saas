using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tasks.GetTasks;

public sealed class GetTasksHandler(
    ITaskItemRepository repository,
    ITenantAccessService tenantAccessService) : IRequestHandler<GetTasksQuery, Result<IReadOnlyList<TaskItem>>>
{
    public async Task<Result<IReadOnlyList<TaskItem>>> Handle(GetTasksQuery request, CancellationToken cancellationToken)
    {
        var tenantAccessResult = await tenantAccessService.GetRequiredAsync(TenantAccessRequirement.Read, cancellationToken);
        if (!tenantAccessResult.IsSuccess)
        {
            return tenantAccessResult.ToTaskItemListResult();
        }

        var tasks = await repository.ListAsync(tenantAccessResult.Value.TenantId, cancellationToken);
        return Result<IReadOnlyList<TaskItem>>.Success(tasks);
    }
}
