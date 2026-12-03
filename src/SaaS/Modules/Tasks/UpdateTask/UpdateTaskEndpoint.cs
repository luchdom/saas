using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tasks.UpdateTask;

public sealed class UpdateTaskEndpoint(IMediator mediator) : Endpoint<UpdateTaskRequest, UpdateTaskResponse>
{
    public override void Configure()
    {
        Put("/api/tasks/{id:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(UpdateTaskRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateTaskCommand(request.Id, request.Title, request.Description), ct);
        await this.SendResultAsync(result, UpdateTaskResponse.FromItem, ct);
    }
}
