using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Tasks.DeleteTask;

public sealed class DeleteTaskEndpoint(IMediator mediator) : EndpointWithoutRequest<EmptyResponse>
{
    public override void Configure()
    {
        Delete("/api/tasks/{id:guid}");
        AllowAnonymous();
        Description(
            builder => builder
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status500InternalServerError),
            clearDefaults: true);
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteTaskCommand(Route<Guid>("id")), ct);
        if (result.IsSuccess)
        {
            await HttpContext.Response.SendNoContentAsync(ct);
            return;
        }

        await this.SendResultAsync(result, static _ => EmptyResponse.Instance, ct);
    }
}
