using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.CompleteTask;

namespace SaaS.Behavioral.Tests;

public sealed class CompleteTaskHandlerTests
{
    [Fact]
    public async Task Handle_Should_Mark_Task_Done_When_Task_Exists()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var repository = new FakeTaskItemRepository(
            new TaskItem(
                Guid.Parse("2236b6ca-89dc-4a56-b545-53ef76896d92"),
                tenantId,
                "Ship the reference slice",
                "Close the task after it is done.",
                TaskItemStatus.InProgress,
                new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc)));
        var handler = new CompleteTaskHandler(repository, new FakeTenantAccessService(tenantId));

        var result = await handler.Handle(new CompleteTaskCommand(repository.Items[0].Id), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(TaskItemStatus.Done, result.Value.Status);
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Task_Is_Already_Done()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var repository = new FakeTaskItemRepository(
            new TaskItem(
                Guid.Parse("981922b5-59fd-497b-a3ce-aa42d0f55ffc"),
                tenantId,
                "Already complete",
                null,
                TaskItemStatus.Done,
                new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 4, 4, 1, 0, 0, DateTimeKind.Utc)));
        var handler = new CompleteTaskHandler(repository, new FakeTenantAccessService(tenantId));

        var result = await handler.Handle(new CompleteTaskCommand(repository.Items[0].Id), CancellationToken.None);

        Assert.Equal(ResultStatus.Conflict, result.Status);
    }

    private sealed class FakeTaskItemRepository(params TaskItem[] items) : ITaskItemRepository
    {
        public List<TaskItem> Items { get; } = [.. items];

        public Task<IReadOnlyList<TaskItem>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<TaskItem>>(Items.Where(item => item.TenantId == tenantId).ToList());
        }

        public Task<TaskItem?> GetByIdAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Items.SingleOrDefault(item => item.TenantId == tenantId && item.Id == taskItemId));
        }

        public Task<TaskItem> AddAsync(TaskItem taskItem, CancellationToken cancellationToken)
        {
            Items.Add(taskItem);
            return Task.FromResult(taskItem);
        }

        public Task<TaskItem> UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken)
        {
            var index = Items.FindIndex(existing => existing.TenantId == taskItem.TenantId && existing.Id == taskItem.Id);
            Items[index] = taskItem;
            return Task.FromResult(taskItem);
        }
    }

    private sealed class FakeTenantAccessService(Guid tenantId) : ITenantAccessService
    {
        public Task<Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement, CancellationToken cancellationToken)
        {
            return Task.FromResult(Result<TenantAccessContext>.Success(new TenantAccessContext(
                tenantId,
                "Example Retail",
                "example-retail",
                Modules.Tenants.TenantStatus.Active,
                "dev-user-001",
                Infrastructure.Authentication.PlatformRole.User,
                Modules.Memberships.MembershipRole.Owner,
                TenantResolutionSource.Header)));
        }
    }
}
