using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tasks.DeleteTask;

public sealed record DeleteTaskCommand(Guid Id) : IRequest<Result<TaskItem>>;
