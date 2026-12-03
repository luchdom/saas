using FastEndpoints;
using FluentValidation;
using SaaS.Modules.Audit;

namespace SaaS.Modules.Memberships.ChangeMembershipRole;

public sealed class ChangeMembershipRoleValidator : Validator<ChangeMembershipRoleRequest>
{
    public ChangeMembershipRoleValidator()
    {
        RuleFor(request => request.TenantId).NotEmpty();
        RuleFor(request => request.MembershipId).NotEmpty();
        RuleFor(request => request.Role)
            .Must(value => !int.TryParse(value, out _) &&
                Enum.TryParse<MembershipRole>(value, true, out var role) && Enum.IsDefined(role))
            .WithMessage("Role must be Owner, Admin, or Member.");
        RuleFor(request => request.ExpectedVersion).GreaterThan(0);
        RuleFor(request => request.Reason)
            .Must(value => string.IsNullOrWhiteSpace(value) || AuditEvent.TryNormalizeAuditReason(value, out _))
            .WithMessage("Reason must be a safe single-line value of at most 500 characters.");
    }
}
