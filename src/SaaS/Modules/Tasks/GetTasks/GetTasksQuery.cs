using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tasks.GetTasks;

public sealed record GetTasksQuery : IRequest<Result<IReadOnlyList<TaskItem>>>;
