using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tasks;

public static class TaskResultMappings
{
    public static Result<TaskItem> ToTaskItemResult(this Result<TenantAccessContext> result)
    {
        return result.Status switch
        {
            ResultStatus.Invalid => Result<TaskItem>.Invalid(result.ValidationErrors),
            ResultStatus.Unauthorized => Result<TaskItem>.Unauthorized(),
            ResultStatus.Forbidden => Result<TaskItem>.Forbidden(),
            ResultStatus.NotFound => Result<TaskItem>.NotFound(result.Errors.FirstOrDefault() ?? TaskItemErrors.NotFound),
            _ => Result<TaskItem>.Error(result.Errors.FirstOrDefault() ?? "Tenant access resolution failed.")
        };
    }

    public static Result<IReadOnlyList<TaskItem>> ToTaskItemListResult(this Result<TenantAccessContext> result)
    {
        return result.Status switch
        {
            ResultStatus.Invalid => Result<IReadOnlyList<TaskItem>>.Invalid(result.ValidationErrors),
            ResultStatus.Unauthorized => Result<IReadOnlyList<TaskItem>>.Unauthorized(),
            ResultStatus.Forbidden => Result<IReadOnlyList<TaskItem>>.Forbidden(),
            ResultStatus.NotFound => Result<IReadOnlyList<TaskItem>>.NotFound(result.Errors.FirstOrDefault() ?? TaskItemErrors.NotFound),
            _ => Result<IReadOnlyList<TaskItem>>.Error(result.Errors.FirstOrDefault() ?? "Tenant access resolution failed.")
        };
    }
}
