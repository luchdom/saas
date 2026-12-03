using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tasks.CreateTask;

public sealed class CreateTaskEndpoint(IMediator mediator) : Endpoint<CreateTaskRequest, CreateTaskResponse>
{
    public override void Configure()
    {
        Post("/api/tasks");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CreateTaskRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateTaskCommand(request.Title, request.Description), ct);
        await this.SendResultAsync(result, CreateTaskResponse.FromItem, ct);
    }
}
