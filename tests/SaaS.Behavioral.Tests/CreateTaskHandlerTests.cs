using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.CreateTask;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Behavioral.Tests;

public sealed class CreateTaskHandlerTests
{
    [Fact]
    public async Task Handle_Should_Create_Task_When_Title_Is_Valid()
    {
        var repository = new FakeTaskItemRepository();
        var tenantAccessService = new FakeTenantAccessService(Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"));
        var handler = new CreateTaskHandler(repository, tenantAccessService);

        var result = await handler.Handle(new CreateTaskCommand("Ship backlog wave 1", "Implement the first backend slice."), CancellationToken.None);

        Assert.Equal(Ardalis.Result.ResultStatus.Created, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal("Ship backlog wave 1", result.Value.Title);
        Assert.Equal(tenantAccessService.Context.TenantId, result.Value.TenantId);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task Handle_Should_Return_Invalid_When_Title_Is_Missing()
    {
        var repository = new FakeTaskItemRepository();
        var handler = new CreateTaskHandler(repository, new FakeTenantAccessService(Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201")));

        var result = await handler.Handle(new CreateTaskCommand("   ", null), CancellationToken.None);

        Assert.Equal(Ardalis.Result.ResultStatus.Invalid, result.Status);
        Assert.Empty(repository.Items);
    }

    private sealed class FakeTenantAccessService(Guid tenantId) : ITenantAccessService
    {
        public TenantAccessContext Context { get; } = new(
            tenantId,
            "Example Retail",
            "example-retail",
            Modules.Tenants.TenantStatus.Active,
            "dev-user-001",
            Infrastructure.Authentication.PlatformRole.User,
            Modules.Memberships.MembershipRole.Owner,
            TenantResolutionSource.Header);

        public Task<Ardalis.Result.Result<TenantAccessContext>> GetRequiredAsync(TenantAccessRequirement requirement, CancellationToken cancellationToken)
        {
            return Task.FromResult(Ardalis.Result.Result<TenantAccessContext>.Success(Context));
        }
    }

    private sealed class FakeTaskItemRepository : ITaskItemRepository
    {
        public List<TaskItem> Items { get; } = [];

        public Task<IReadOnlyList<TaskItem>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<TaskItem>>(Items.Where(task => task.TenantId == tenantId).ToList());
        }

        public Task<TaskItem?> GetByIdAsync(Guid tenantId, Guid taskItemId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Items.SingleOrDefault(taskItem => taskItem.TenantId == tenantId && taskItem.Id == taskItemId));
        }

        public Task<TaskItem> AddAsync(TaskItem taskItem, CancellationToken cancellationToken)
        {
            Items.Add(taskItem);
            return Task.FromResult(taskItem);
        }

        public Task<TaskItem> UpdateAsync(TaskItem taskItem, CancellationToken cancellationToken)
        {
            var index = Items.FindIndex(existingTask => existingTask.TenantId == taskItem.TenantId && existingTask.Id == taskItem.Id);
            if (index >= 0)
            {
                Items[index] = taskItem;
            }
            else
            {
                Items.Add(taskItem);
            }

            return Task.FromResult(taskItem);
        }
    }
}
