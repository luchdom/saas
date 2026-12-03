using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Catalog;

internal static class CatalogResultMappings
{
    public static Result<CatalogListPage> ToCatalogListResult(this Result<TenantAccessContext> result) => result.Status switch
    {
        ResultStatus.Unauthorized => Result<CatalogListPage>.Unauthorized(),
        ResultStatus.Forbidden => Result<CatalogListPage>.Forbidden(),
        ResultStatus.NotFound => Result<CatalogListPage>.NotFound(),
        ResultStatus.Invalid => Result<CatalogListPage>.Invalid(result.ValidationErrors),
        _ => Result<CatalogListPage>.Error()
    };

    public static Result<CatalogItem> ToCatalogItemResult(this Result<TenantAccessContext> result) => result.Status switch
    {
        ResultStatus.Unauthorized => Result<CatalogItem>.Unauthorized(),
        ResultStatus.Forbidden => Result<CatalogItem>.Forbidden(),
        ResultStatus.NotFound => Result<CatalogItem>.NotFound(),
        ResultStatus.Invalid => Result<CatalogItem>.Invalid(result.ValidationErrors),
        _ => Result<CatalogItem>.Error()
    };
}
