using FastEndpoints;
using MediatR;
using SaaS.Shared.Results;

namespace SaaS.Modules.Catalog.ListManagedCatalog;

public sealed class ListManagedCatalogEndpoint(IMediator mediator) : Endpoint<ListManagedCatalogRequest, ListManagedCatalogResponse>
{
    public override void Configure()
    {
        Get("/api/catalog/manage");
        AllowAnonymous();
    }

    public override async Task HandleAsync(ListManagedCatalogRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new ListManagedCatalogQuery(request.Type, request.Search, request.Page, request.PageSize), ct);
        await this.SendResultAsync(result, ListManagedCatalogResponse.FromPage, ct);
    }
}
