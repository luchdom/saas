using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tasks.CreateTask;

public sealed class CreateTaskHandler(
    ITaskItemRepository repository,
    ITenantAccessService tenantAccessService) : IRequestHandler<CreateTaskCommand, Result<TaskItem>>
{
    public async Task<Result<TaskItem>> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        var tenantAccessResult = await tenantAccessService.GetRequiredAsync(TenantAccessRequirement.Write, cancellationToken);
        if (!tenantAccessResult.IsSuccess)
        {
            return tenantAccessResult.ToTaskItemResult();
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Result<TaskItem>.Invalid(new ValidationError
            {
                Identifier = nameof(request.Title),
                ErrorMessage = TaskItemErrors.MissingTitle
            });
        }

        var now = DateTime.UtcNow;
        var taskItem = new TaskItem(
            Guid.NewGuid(),
            tenantAccessResult.Value.TenantId,
            request.Title.Trim(),
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            TaskItemStatus.Todo,
            now,
            now);

        var created = await repository.AddAsync(taskItem, cancellationToken);
        return Result<TaskItem>.Created(created);
    }
}
