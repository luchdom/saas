using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tasks.UpdateTask;

public sealed record UpdateTaskCommand(Guid Id, string Title, string? Description) : IRequest<Result<TaskItem>>;
