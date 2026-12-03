using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Catalog.ListCatalog;

public sealed class ListCatalogEndpoint(IMediator mediator) : Endpoint<ListCatalogRequest, ListCatalogResponse>
{
    public override void Configure()
    {
        Get("/api/catalog");
        AllowAnonymous();
    }
    public override async Task HandleAsync(ListCatalogRequest request, CancellationToken ct) =>
        await this.SendResultAsync(await mediator.Send(new ListCatalogQuery(request.Type, request.Search, request.Page, request.PageSize), ct), ListCatalogResponse.FromPage, ct);
}
