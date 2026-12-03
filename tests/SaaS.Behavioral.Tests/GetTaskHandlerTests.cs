using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.GetTask;

namespace SaaS.Behavioral.Tests;

public sealed class GetTaskHandlerTests
{
    [Fact]
    public async Task Handle_Should_Return_Task_When_It_Exists()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var taskItem = new TaskItem(
            Guid.Parse("b909d3d1-9bf8-4630-b79c-9b25752fe595"),
            tenantId,
            "Inspect one task",
            "Fetch an individual task by id.",
            TaskItemStatus.Todo,
            new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc));
        var handler = new GetTaskHandler(new FakeTaskItemRepository(taskItem), new FakeTenantAccessService(tenantId));

        var result = await handler.Handle(new GetTaskQuery(taskItem.Id), CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(taskItem.Id, result.Value.Id);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Task_Does_Not_Exist()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var handler = new GetTaskHandler(new FakeTaskItemRepository(), new FakeTenantAccessService(tenantId));

        var result = await handler.Handle(new GetTaskQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    private sealed class FakeTaskItemRepository(params TaskItem[] items) : ITaskItemRepository
    {
        private readonly List<TaskItem> _items = [.. items];

        public Task<IReadOnlyList<TaskItem>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<TaskItem>>(_items.Where(item => item.TenantId == tenantId).ToList());
        }

        public Task<TaskItem?> GetByIdAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken)
        {
            return Task.FromResult(_items.SingleOrDefault(item => item.TenantId == tenantId && item.Id == taskItemId));
        }

        public Task<TaskItem> AddAsync(TaskItem taskItem, CancellationToken cancellationToken)
        {
            _items.Add(taskItem);
            return Task.FromResult(taskItem);
        }

        public Task<TaskItem> UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken)
        {
            var index = _items.FindIndex(existing => existing.TenantId == taskItem.TenantId && existing.Id == taskItem.Id);
            _items[index] = taskItem;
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
