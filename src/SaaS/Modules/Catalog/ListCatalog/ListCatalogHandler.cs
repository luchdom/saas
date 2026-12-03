using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Catalog.ListCatalog;

public sealed class ListCatalogHandler(ICatalogRepository repository, ITenantAccessService tenantAccessService)
    : IRequestHandler<ListCatalogQuery, Result<CatalogListPage>>
{
    public async Task<Result<CatalogListPage>> Handle(ListCatalogQuery request, CancellationToken cancellationToken)
    {
        var tenantAccess = await tenantAccessService.GetRequiredAsync(TenantAccessRequirement.Read, cancellationToken);
        if (!tenantAccess.IsSuccess) return tenantAccess.ToCatalogListResult();
        if (request.Page is < 1 or > 10_000)
            return Result<CatalogListPage>.Invalid(new ValidationError { Identifier = nameof(request.Page), ErrorMessage = "Page must be between 1 and 10000." });
        if (request.PageSize is < 1 or > 48)
            return Result<CatalogListPage>.Invalid(new ValidationError { Identifier = nameof(request.PageSize), ErrorMessage = "Page size must be between 1 and 48." });
        if (request.Search is { Length: > 160 })
            return Result<CatalogListPage>.Invalid(new ValidationError { Identifier = nameof(request.Search), ErrorMessage = "Search must not exceed 160 characters." });
        CatalogItemType? type = null;
        if (!string.IsNullOrWhiteSpace(request.Type))
        {
            if (!CatalogItemTypeParser.TryParse(request.Type, out var parsedType))
                return Result<CatalogListPage>.Invalid(new ValidationError { Identifier = nameof(request.Type), ErrorMessage = "Unsupported catalog type." });
            type = parsedType;
        }
        return Result<CatalogListPage>.Success(await repository.ListAsync(new CatalogListCriteria(
            tenantAccess.Value.TenantId, type, request.Search, request.Page, request.PageSize), cancellationToken));
    }
}
