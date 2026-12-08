using System.Data;
using System.Linq.Expressions;
using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaaS.Infrastructure.Tenancy;
using SaaS.Modules.Audit;
using SaaS.Modules.Customers.Data.Entities;
using SaaS.Modules.Customers.Data.Mappers;
using SaaS.Shared.Persistence;

namespace SaaS.Modules.Customers.Data.Repositories;

internal sealed class CustomerRepository(
    CustomersDbContext dbContext,
    PeopleDirectoryAccess access,
    IAuditEventWriter audit,
    TimeProvider clock) : ICustomerRepository, ICustomerPickerReader
{
    private const long CustomerCreationLockSeed = 0x43555354;
    private static readonly Expression<Func<CustomerEntity, Customer>> FullProfile =
        item => new Customer(item.Id, new(item.FullName, item.Email, item.Phone, item.AvatarColor, item.Tag), item.Version);
    private static readonly Expression<Func<CustomerEntity, CustomerPickerEntry>> PickerProfile =
        item => new CustomerPickerEntry(item.Id, item.FullName, item.Email, item.AvatarColor, item.Tag);

    public Task<CustomerPage<Customer>> ListAsync(Guid tenantId, CustomerSearch search, CancellationToken cancellationToken) =>
        ListPageAsync(Search(ActiveCustomers(tenantId), search.Text, picker: false), search, FullProfile, cancellationToken);

    public Task<Customer?> GetAsync(Guid tenantId, Guid id, CancellationToken cancellationToken) =>
        ActiveCustomers(tenantId).Where(item => item.Id == id).Select(FullProfile).SingleOrDefaultAsync(cancellationToken);

    public Task<CustomerPage<CustomerPickerEntry>> ListPickerAsync(Guid tenantId, CustomerSearch search, CancellationToken cancellationToken) =>
        ListPageAsync(Search(ActiveCustomers(tenantId), search.Text, picker: true), search, PickerProfile, cancellationToken);

    public Task<CustomerPickerEntry?> GetPickerAsync(Guid tenantId, Guid id, CancellationToken cancellationToken) =>
        ActiveCustomers(tenantId).Where(item => item.Id == id).Select(PickerProfile).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, CustomerPickerEntry>> GetPickersAsync(
        Guid tenantId, Guid[] ids, CancellationToken cancellationToken) =>
        await ActiveCustomers(tenantId).AsNoTracking().Where(item => ids.Contains(item.Id)).Select(PickerProfile)
            .ToDictionaryAsync(item => item.Id, cancellationToken);

    public Task<Result<Customer>> CreateAsync(PersonDirectoryActor actor, Guid requestId, CustomerDetails details, CancellationToken cancellationToken) =>
        WriteAsync(actor, AuditActions.CustomerCreated, managerOnly: false, async token =>
        {
            // An intent belongs to one shop. A customer ID in another shop has no effect on this creation.
            var intent = $"{actor.TenantId:N}:{requestId:N}";
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({intent}, {CustomerCreationLockSeed}))", token);

            var saved = await dbContext.Customers.AsNoTracking()
                .SingleOrDefaultAsync(item => item.TenantId == actor.TenantId && item.Id == requestId, token);
            if (saved is not null)
            {
                return saved is { ArchivedAtUtc: null, Version: 1 } && CustomerDataMapper.Details(saved) == details
                    ? Result<Customer>.Success(CustomerDataMapper.ToModel(saved))
                    : Result<Customer>.Conflict("This client creation request was already used. Reload Clients before trying again.");
            }

            var now = clock.GetUtcNow();
            var item = new CustomerEntity { TenantId = actor.TenantId, Id = requestId, CreatedAtUtc = now, UpdatedAtUtc = now };
            CustomerDataMapper.Apply(item, details);
            dbContext.Customers.Add(item);
            return Result<Customer>.Created(CustomerDataMapper.ToModel(item));
        }, cancellationToken);

    public Task<Result<Customer>> UpdateAsync(PersonDirectoryActor actor, Guid id, long expectedVersion, CustomerDetails details,
        CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, expectedVersion, AuditActions.CustomerUpdated, managerOnly: false,
            (item, _) => CustomerDataMapper.Apply(item, details), cancellationToken);

    public Task<Result<Customer>> ArchiveAsync(PersonDirectoryActor actor, Guid id, long expectedVersion, CancellationToken cancellationToken) =>
        ChangeAsync(actor, id, expectedVersion, AuditActions.CustomerArchived, managerOnly: true,
            (item, now) => item.ArchivedAtUtc = now, cancellationToken);

    private Task<Result<Customer>> ChangeAsync(PersonDirectoryActor actor, Guid id, long expectedVersion, string action, bool managerOnly,
        Action<CustomerEntity, DateTimeOffset> change, CancellationToken cancellationToken) =>
        WriteAsync(actor, action, managerOnly, async token =>
        {
            var item = await dbContext.Customers.SingleOrDefaultAsync(entry =>
                entry.TenantId == actor.TenantId && entry.Id == id && entry.ArchivedAtUtc == null, token);
            if (item is null)
                return Result<Customer>.NotFound();
            if (item.Version != expectedVersion)
                return Stale();

            var now = clock.GetUtcNow();
            change(item, now);
            item.UpdatedAtUtc = now;
            item.Version++;
            return Result<Customer>.Success(CustomerDataMapper.ToModel(item));
        }, cancellationToken);

    private async Task<Result<Customer>> WriteAsync(PersonDirectoryActor actor, string action, bool managerOnly,
        Func<CancellationToken, Task<Result<Customer>>> operation, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            var shared = new SharedRelationalTransaction(dbContext.Database.GetDbConnection(), transaction.GetDbTransaction());
            if (!await access.CanWriteAsync(actor, managerOnly, shared, cancellationToken))
                return Result<Customer>.Forbidden();

            var result = await operation(cancellationToken);
            if (!result.IsSuccess || !dbContext.ChangeTracker.HasChanges())
                return result;

            await dbContext.SaveChangesAsync(cancellationToken);
            await audit.WriteAsync(new AuditEvent(Guid.NewGuid(), actor.UserId, null, actor.TenantId,
                action, AuditOutcome.Succeeded, actor.CorrelationId, clock.GetUtcNow()), shared, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return Stale();
        }
    }

    private IQueryable<CustomerEntity> ActiveCustomers(Guid tenantId) =>
        dbContext.Customers.AsNoTracking().Where(item => item.TenantId == tenantId && item.ArchivedAtUtc == null);

    private static async Task<CustomerPage<T>> ListPageAsync<T>(IQueryable<CustomerEntity> query, CustomerSearch options,
        Expression<Func<CustomerEntity, T>> projection, CancellationToken cancellationToken)
    {
        var count = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(item => item.FullName).ThenBy(item => item.Id)
            .Skip((options.Page - 1) * options.PageSize).Take(options.PageSize)
            .Select(projection).ToListAsync(cancellationToken);
        return new(items, options.Page, options.PageSize, count);
    }

    private static IQueryable<CustomerEntity> Search(IQueryable<CustomerEntity> query, string text, bool picker)
    {
        if (text.Length == 0)
            return query;

        const string escape = "\\";
        var pattern = "%" + text.Replace(escape, escape + escape, StringComparison.Ordinal)
            .Replace("%", escape + "%", StringComparison.Ordinal).Replace("_", escape + "_", StringComparison.Ordinal) + "%";

        if (picker)
            return query.Where(item => EF.Functions.ILike(item.FullName, pattern, escape) ||
                item.Email != null && EF.Functions.ILike(item.Email, pattern, escape) ||
                EF.Functions.ILike(item.Tag, pattern, escape));

        var digits = text.All(character => char.IsAsciiDigit(character) || " +().-/".Contains(character))
            ? CustomerProfileRules.PhoneDigits(text)
            : null;
        return query.Where(item => EF.Functions.ILike(item.FullName, pattern, escape) ||
            item.Email != null && EF.Functions.ILike(item.Email, pattern, escape) ||
            item.Phone != null && EF.Functions.ILike(item.Phone, pattern, escape) ||
            digits != null && digits != "" && item.PhoneDigits != null && item.PhoneDigits.Contains(digits));
    }

    private static Result<Customer> Stale() => Result<Customer>.Conflict("This client changed. Reload Clients before trying again.");
}
