using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tasks.CreateTask;

public sealed record CreateTaskCommand(string Title, string? Description) : IRequest<Result<TaskItem>>;
