using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tasks.UpdateTask;

public sealed class UpdateTaskHandler(
    ITaskItemRepository repository,
    ITenantAccessService tenantAccessService) : IRequestHandler<UpdateTaskCommand, Result<TaskItem>>
{
    public async Task<Result<TaskItem>> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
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

        var existingTask = await repository.GetByIdAsync(tenantAccessResult.Value.TenantId, request.Id, cancellationToken);
        if (existingTask is null)
        {
            return Result<TaskItem>.NotFound(TaskItemErrors.NotFound);
        }

        var updatedTask = existingTask with
        {
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            UpdatedAtUtc = DateTime.UtcNow
        };

        var savedTask = await repository.UpdateAsync(updatedTask, cancellationToken);
        return Result<TaskItem>.Success(savedTask);
    }
}
