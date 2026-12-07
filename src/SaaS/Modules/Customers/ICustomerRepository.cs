using Ardalis.Result;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers;

internal interface ICustomerRepository
{
    Task<CustomerPage<Customer>> ListAsync(Guid tenantId, CustomerSearch search, CancellationToken cancellationToken);
    Task<Customer?> GetAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);
    Task<CustomerPage<CustomerPickerEntry>> ListPickerAsync(Guid tenantId, CustomerSearch search, CancellationToken cancellationToken);
    Task<CustomerPickerEntry?> GetPickerAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);
    Task<Result<Customer>> CreateAsync(PersonDirectoryActor actor, Guid requestId, CustomerDetails details, CancellationToken cancellationToken);
    Task<Result<Customer>> UpdateAsync(PersonDirectoryActor actor, Guid id, long expectedVersion, CustomerDetails details, CancellationToken cancellationToken);
    Task<Result<Customer>> ArchiveAsync(PersonDirectoryActor actor, Guid id, long expectedVersion, CancellationToken cancellationToken);
}
