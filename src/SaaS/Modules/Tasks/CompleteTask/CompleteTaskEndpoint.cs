using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tasks.CompleteTask;

public sealed class CompleteTaskEndpoint(IMediator mediator) : Endpoint<CompleteTaskRequest, CompleteTaskResponse>
{
    public override void Configure()
    {
        Post("/api/tasks/{id:guid}/complete");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CompleteTaskRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CompleteTaskCommand(request.Id), ct);
        await this.SendResultAsync(result, CompleteTaskResponse.FromItem, ct);
    }
}
