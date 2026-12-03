using FastEndpoints;
using FluentValidation;
using SaaS.Modules.Audit;

namespace SaaS.Modules.Memberships.DeactivateMembership;

public sealed class DeactivateMembershipValidator : Validator<DeactivateMembershipRequest>
{
    public DeactivateMembershipValidator()
    {
        RuleFor(request => request.TenantId).NotEmpty();
        RuleFor(request => request.MembershipId).NotEmpty();
        RuleFor(request => request.ExpectedVersion).GreaterThan(0);
        RuleFor(request => request.Reason)
            .Must(value => string.IsNullOrWhiteSpace(value) || AuditEvent.TryNormalizeAuditReason(value, out _))
            .WithMessage("Reason must be a safe single-line value of at most 500 characters.");
    }
}
