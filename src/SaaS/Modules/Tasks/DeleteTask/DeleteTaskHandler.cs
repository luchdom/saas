using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tasks.DeleteTask;

public sealed class DeleteTaskHandler(
    ITaskItemDeletionRepository repository,
    ITenantAccessService tenantAccessService) : IRequestHandler<DeleteTaskCommand, Result<TaskItem>>
{
    public async Task<Result<TaskItem>> Handle(DeleteTaskCommand request, CancellationToken cancellationToken)
    {
        var tenantAccessResult = await tenantAccessService.GetRequiredAsync(TenantAccessRequirement.Write, cancellationToken);
        if (!tenantAccessResult.IsSuccess)
        {
            return tenantAccessResult.ToTaskItemResult();
        }

        var deletedTask = await repository.DeleteAsync(
            tenantAccessResult.Value.TenantId,
            request.Id,
            cancellationToken);

        return deletedTask is null
            ? Result<TaskItem>.NotFound(TaskItemErrors.NotFound)
            : Result<TaskItem>.Success(deletedTask);
    }
}
