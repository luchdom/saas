using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Catalog.ArchiveCatalogItem;

public sealed class ArchiveCatalogItemEndpoint(IMediator mediator) : EndpointWithoutRequest<EmptyResponse>
{
    public override void Configure()
    {
        Delete("/api/catalog/manage/items/{id:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await mediator.Send(new ArchiveCatalogItemCommand(Route<Guid>("id"),
            Query<long>("expectedVersion", isRequired: false)), ct);
        if (result.IsSuccess)
            await HttpContext.Response.SendNoContentAsync(ct);
        else
            await this.SendResultAsync(result, static _ => EmptyResponse.Instance, ct);
    }
}
