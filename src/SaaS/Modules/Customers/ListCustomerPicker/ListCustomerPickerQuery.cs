using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Customers.ListCustomerPicker;

internal sealed record ListCustomerPickerQuery(string? Search, int Page, int PageSize) : IRequest<Result<CustomerPage<CustomerPickerEntry>>>
{
    public override string ToString() => GetType().ToString();
}
