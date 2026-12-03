using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tasks.GetTask;

public sealed record GetTaskQuery(Guid Id) : IRequest<Result<TaskItem>>;
