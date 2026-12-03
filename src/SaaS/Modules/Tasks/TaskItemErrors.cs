namespace SaaS.Modules.Tasks;

public static class TaskItemErrors
{
    public const string MissingTitle = "A task title is required.";
    public const string MissingTenant = "A tenant header is required for task operations.";
    public const string InvalidTenant = "The tenant header value must be a valid GUID.";
    public const string NotFound = "The requested task could not be found for the current tenant.";
    public const string AlreadyCompleted = "The requested task is already completed.";
}
