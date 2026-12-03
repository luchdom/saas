using FastEndpoints;
using FluentValidation;

namespace SaaS.Modules.Tenants.GetTenant;

public sealed class GetTenantValidator : Validator<GetTenantRequest>
{
    public GetTenantValidator()
    {
        RuleFor(request => request.Slug)
            .NotEmpty()
            .MaximumLength(100);
    }
}
