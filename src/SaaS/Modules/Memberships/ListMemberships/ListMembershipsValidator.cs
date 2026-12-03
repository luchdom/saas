using FastEndpoints;
using FluentValidation;

namespace SaaS.Modules.Memberships.ListMemberships;

public sealed class ListMembershipsValidator : Validator<ListMembershipsRequest>
{
    public ListMembershipsValidator()
    {
        RuleFor(item => item.TenantId).NotEmpty();
        RuleFor(item => item.Page).InclusiveBetween(1, 10_000);
        RuleFor(item => item.PageSize).InclusiveBetween(1, 100);
        RuleFor(item => item.Search)
            .MaximumLength(100)
            .Must(value => string.IsNullOrWhiteSpace(value) || value.Trim().Length >= 2)
            .WithMessage("Search must contain at least two characters when provided.");
        RuleFor(item => item.Status)
            .Must(value => string.IsNullOrWhiteSpace(value) ||
                !int.TryParse(value, out _) &&
                Enum.TryParse<MembershipStatus>(value, true, out var status) && Enum.IsDefined(status))
            .WithMessage("Status must be Active or Inactive.");
    }
}
