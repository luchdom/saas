using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.DeleteTask;

namespace SaaS.Behavioral.Tests;

public sealed class DeleteTaskHandlerTests
{
    private static readonly Guid TenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");

    [Fact]
    public async Task Handle_Should_Delete_Task_For_Resolved_Tenant()
    {
        var taskItem = CreateTask(TenantId);
        var repository = new FakeDeletionRepository(taskItem);
        var tenantAccess = new FakeTenantAccessService(Result<TenantAccessContext>.Success(CreateAccessContext(TenantId)));
        var handler = new DeleteTaskHandler(repository, tenantAccess);

        var result = await handler.Handle(new DeleteTaskCommand(taskItem.Id), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal(TenantAccessRequirement.Write, tenantAccess.Requirement);
        Assert.Equal(TenantId, repository.TenantId);
        Assert.Equal(taskItem.Id, repository.TaskItemId);
        Assert.Equal(1, repository.CallCount);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Resolved_Tenant_Does_Not_Own_Task()
    {
        var repository = new FakeDeletionRepository();
        var tenantAccess = new FakeTenantAccessService(Result<TenantAccessContext>.Success(CreateAccessContext(TenantId)));
        var handler = new DeleteTaskHandler(repository, tenantAccess);

        var result = await handler.Handle(new DeleteTaskCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Equal(TenantId, repository.TenantId);
        Assert.Equal(1, repository.CallCount);
    }

    [Fact]
    public async Task Handle_Should_Preserve_Access_Denial_Without_Calling_Repository()
    {
        var repository = new FakeDeletionRepository(CreateTask(TenantId));
        var tenantAccess = new FakeTenantAccessService(Result<TenantAccessContext>.Forbidden());
        var handler = new DeleteTaskHandler(repository, tenantAccess);

        var result = await handler.Handle(new DeleteTaskCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        Assert.Equal(TenantAccessRequirement.Write, tenantAccess.Requirement);
        Assert.Equal(0, repository.CallCount);
    }

    private static TaskItem CreateTask(Guid tenantId)
    {
        return new TaskItem(
            Guid.Parse("cad1e52b-1f57-420a-a6e8-01e7a532b65e"),
            tenantId,
            "Delete this task",
            "Exercise tenant-safe deletion.",
            TaskItemStatus.Todo,
            new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc));
    }

    private static TenantAccessContext CreateAccessContext(Guid tenantId)
    {
        return new TenantAccessContext(
            tenantId,
            "Example Retail",
            "example-retail",
            Modules.Tenants.TenantStatus.Active,
            "dev-user-001",
            Infrastructure.Authentication.PlatformRole.User,
            Modules.Memberships.MembershipRole.Owner,
            TenantResolutionSource.Header);
    }

    private sealed class FakeDeletionRepository(TaskItem? taskItem = null) : ITaskItemDeletionRepository
    {
        public int CallCount { get; private set; }

        public Guid? TenantId { get; private set; }

        public Guid? TaskItemId { get; private set; }

        public Task<TaskItem?> DeleteAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken)
        {
            CallCount++;
            TenantId = tenantId;
            TaskItemId = taskItemId;
            return Task.FromResult(taskItem?.TenantId == tenantId && taskItem.Id == taskItemId ? taskItem : null);
        }
    }

    private sealed class FakeTenantAccessService(Result<TenantAccessContext> result) : ITenantAccessService
    {
        public TenantAccessRequirement? Requirement { get; private set; }

        public Task<Result<TenantAccessContext>> GetRequiredAsync(
            TenantAccessRequirement requirement,
            CancellationToken cancellationToken)
        {
            Requirement = requirement;
            return Task.FromResult(result);
        }
    }
}
