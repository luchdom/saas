using SaaS.Modules.Tasks;
using SaaS.Modules.Tasks.Data.Entities;
using SaaS.Modules.Tasks.Data.Mappers;

namespace SaaS.Behavioral.Tests;

public sealed class TaskItemDataMapperTests
{
    [Fact]
    public void ToModel_Should_Map_Entity_To_App_Model()
    {
        var createdAt = new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc);
        var entity = new TaskItemEntity
        {
            Id = Guid.Parse("8b6f0f03-c2c3-48be-a279-6a9ad6e5f099"),
            TenantId = Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"),
            Title = "Mapper test",
            Description = "Verify entity to app mapping.",
            Status = TaskItemStatus.InProgress.ToString(),
            CreatedAtUtc = createdAt,
            UpdatedAtUtc = createdAt
        };

        var model = TaskItemDataMapper.ToModel(entity);

        Assert.Equal(entity.Id, model.Id);
        Assert.Equal(entity.TenantId, model.TenantId);
        Assert.Equal(entity.Title, model.Title);
        Assert.Equal(TaskItemStatus.InProgress, model.Status);
    }

    [Fact]
    public void ToEntity_Should_Map_App_Model_To_Entity()
    {
        var createdAt = new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc);
        var model = new TaskItem(
            Guid.Parse("8b6f0f03-c2c3-48be-a279-6a9ad6e5f100"),
            Guid.Parse("4f6ec8df-c4f4-4577-9fb5-4cbbfcb03201"),
            "Entity mapper test",
            "Verify app model to entity mapping.",
            TaskItemStatus.Done,
            createdAt,
            createdAt);

        var entity = TaskItemDataMapper.ToEntity(model);

        Assert.Equal(model.Id, entity.Id);
        Assert.Equal(model.TenantId, entity.TenantId);
        Assert.Equal(model.Title, entity.Title);
        Assert.Equal(TaskItemStatus.Done.ToString(), entity.Status);
    }
}
