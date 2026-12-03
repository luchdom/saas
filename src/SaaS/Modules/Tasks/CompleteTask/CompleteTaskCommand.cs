using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tasks.CompleteTask;

public sealed record CompleteTaskCommand(Guid Id) : IRequest<Result<TaskItem>>;
