using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.UpdateTask;

namespace SaaS.Behavioral.Tests;

public sealed class UpdateTaskHandlerTests
{
    [Fact]
    public async Task Handle_Should_Update_Task_When_It_Exists()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var repository = new FakeTaskItemRepository(
            new TaskItem(
                Guid.Parse("cad1e52b-1f57-420a-a6e8-01e7a532b65e"),
                tenantId,
                "Old title",
                "Old description",
                TaskItemStatus.Todo,
                new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc)));
        var handler = new UpdateTaskHandler(repository, new FakeTenantAccessService(tenantId));

        var result = await handler.Handle(
            new UpdateTaskCommand(repository.Items[0].Id, "Updated title", "Updated description"),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal("Updated title", result.Value.Title);
        Assert.Equal("Updated description", result.Value.Description);
        Assert.Equal(TaskItemStatus.Todo, result.Value.Status);
    }

    [Fact]
    public async Task Handle_Should_Return_Invalid_When_Title_Is_Missing()
    {
        var tenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201");
        var repository = new FakeTaskItemRepository(
            new TaskItem(
                Guid.Parse("5c38a935-3a0c-4417-ae97-b7dab955fc29"),
                tenantId,
                "Original title",
                null,
                TaskItemStatus.InProgress,
                new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc)));
        var handler = new UpdateTaskHandler(repository, new FakeTenantAccessService(tenantId));

        var result = await handler.Handle(
            new UpdateTaskCommand(repository.Items[0].Id, "   ", "Ignored"),
            CancellationToken.None);

        Assert.Equal(ResultStatus.Invalid, result.Status);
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
