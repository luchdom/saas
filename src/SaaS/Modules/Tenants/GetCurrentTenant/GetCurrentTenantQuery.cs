using Ardalis.Result;
using MediatR;
using SaaS.Infrastructure.Tenancy;

namespace SaaS.Modules.Tenants.GetCurrentTenant;

public sealed record GetCurrentTenantQuery : IRequest<Result<TenantAccessContext>>;
