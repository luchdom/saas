using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SaaS.Modules.Catalog.Data.Entities;
using SaaS.Modules.Catalog.Data.Mappers;

namespace SaaS.Modules.Catalog.Data.Repositories;

public sealed class CatalogRepository(CatalogDbContext dbContext) : ICatalogRepository
{
    private const int MaximumPageSize = 48;

    public async Task<CatalogListPage> ListAsync(CatalogListCriteria criteria, CancellationToken cancellationToken)
    {
        var page = Math.Max(criteria.Page, 1);
        var pageSize = Math.Clamp(criteria.PageSize, 1, MaximumPageSize);
        var normalizedSearch = CatalogSearchNormalizer.Normalize(criteria.Search);
        if (normalizedSearch.Length == 0)
        {
            var query = dbContext.CatalogItems.AsNoTracking()
                .Where(item => item.TenantId == criteria.TenantId && item.IsActive);
            if (criteria.Type is { } type)
                query = query.Where(item => item.Type == type.ToString());

            var total = await query.CountAsync(cancellationToken);
            var items = await query.OrderBy(item => item.Name).ThenBy(item => item.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
            return new CatalogListPage(items.Select(CatalogItemDataMapper.ToModel).ToList(), page, pageSize, total, CatalogViewMode.Grid);
        }

        var searchPage = await QueryRankedIdsAsync(criteria.TenantId, normalizedSearch, page, pageSize, cancellationToken);
        if (searchPage.Ids.Count == 0)
            return new CatalogListPage([], page, pageSize, searchPage.TotalCount, CatalogViewMode.Grid);

        var entities = await dbContext.CatalogItems.AsNoTracking()
            .Where(item => searchPage.Ids.Contains(item.Id))
            .ToListAsync(cancellationToken);
        var byId = entities.ToDictionary(item => item.Id);
        var ordered = searchPage.Ids.Where(byId.ContainsKey).Select(id => CatalogItemDataMapper.ToModel(byId[id])).ToList();
        return new CatalogListPage(ordered, page, pageSize, searchPage.TotalCount, CatalogViewMode.Grid);
    }

    public async Task<CatalogItem?> GetByIdAsync(Guid tenantId, Guid itemId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.CatalogItems.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == itemId && item.IsActive, cancellationToken);
        return entity is null ? null : CatalogItemDataMapper.ToModel(entity);
    }

    public async Task<CatalogItem> AddAsync(CatalogItem item, CancellationToken cancellationToken)
    {
        CatalogItemRules.EnsureValid(item);
        var entity = CatalogItemDataMapper.ToEntity(item);
        dbContext.CatalogItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CatalogItemDataMapper.ToModel(entity);
    }

    public async Task<CatalogItem> UpdateAsync(CatalogItem item, CancellationToken cancellationToken)
    {
        CatalogItemRules.EnsureValid(item);
        var entity = await dbContext.CatalogItems.SingleAsync(existing => existing.TenantId == item.TenantId && existing.Id == item.Id, cancellationToken);
        CatalogItemDataMapper.Apply(entity, item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CatalogItemDataMapper.ToModel(entity);
    }

    public async Task<CatalogItem?> ArchiveAsync(Guid tenantId, Guid itemId, DateTime archivedAtUtc, CancellationToken cancellationToken)
    {
        var entity = await dbContext.CatalogItems.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == itemId, cancellationToken);
        if (entity is null) return null;
        entity.IsActive = false;
        entity.UpdatedAtUtc = archivedAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);
        return CatalogItemDataMapper.ToModel(entity);
    }

    private async Task<(IReadOnlyList<Guid> Ids, int TotalCount)> QueryRankedIdsAsync(
        Guid tenantId, string normalizedSearch, int page, int pageSize, CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var closeConnection = connection.State == ConnectionState.Closed;
        if (closeConnection) await connection.OpenAsync(cancellationToken);
        try
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using (var thresholdCommand = connection.CreateCommand())
            {
                thresholdCommand.Transaction = transaction;
                thresholdCommand.CommandText = "SET LOCAL pg_trgm.similarity_threshold = 0.2";
                await thresholdCommand.ExecuteNonQueryAsync(cancellationToken);
            }
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                WITH matches AS (
                    SELECT id,
                           ts_rank_cd(search_document, websearch_to_tsquery('simple', @query)) AS rank,
                           similarity(search_name, @query) AS similarity
                    FROM catalog_items
                    WHERE tenant_id = @tenantId
                      AND is_active = TRUE
                      AND (search_document @@ websearch_to_tsquery('simple', @query)
                           OR search_document @@ to_tsquery('simple', replace(@query, ' ', ' & ') || ':*')
                           OR search_name % @query)
                )
                SELECT id, count(*) OVER () AS total_count
                FROM matches
                ORDER BY rank DESC, similarity DESC, id
                LIMIT @limit OFFSET @offset;
                """;
            command.Parameters.Add(new NpgsqlParameter("tenantId", tenantId));
            command.Parameters.Add(new NpgsqlParameter("query", normalizedSearch));
            command.Parameters.Add(new NpgsqlParameter("limit", pageSize));
            command.Parameters.Add(new NpgsqlParameter("offset", (page - 1) * pageSize));
            var ids = new List<Guid>();
            var total = 0;
            {
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    ids.Add(reader.GetGuid(0));
                    total = reader.GetInt32(1);
                }
            }
            if (ids.Count == 0)
            {
                await using var countCommand = connection.CreateCommand();
                countCommand.Transaction = transaction;
                countCommand.CommandText = """
                    SELECT count(*) FROM catalog_items
                    WHERE tenant_id = @tenantId AND is_active = TRUE
                      AND (search_document @@ websearch_to_tsquery('simple', @query)
                           OR search_document @@ to_tsquery('simple', replace(@query, ' ', ' & ') || ':*')
                           OR search_name % @query);
                    """;
                countCommand.Parameters.Add(new NpgsqlParameter("tenantId", tenantId));
                countCommand.Parameters.Add(new NpgsqlParameter("query", normalizedSearch));
                total = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture);
            }
            await transaction.CommitAsync(cancellationToken);
            return (ids, total);
        }
        finally
        {
            if (closeConnection) await connection.CloseAsync();
        }
    }
}
