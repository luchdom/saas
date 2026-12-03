using FastEndpoints;
using FluentValidation;
using SaaS.Modules.Audit;

namespace SaaS.Modules.Memberships.AddMembership;

public sealed class AddMembershipValidator : Validator<AddMembershipRequest>
{
    public AddMembershipValidator()
    {
        RuleFor(request => request.TenantId).NotEmpty();
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(request => request.Role)
            .Must(value => !int.TryParse(value, out _) &&
                Enum.TryParse<MembershipRole>(value, true, out var role) && Enum.IsDefined(role))
            .WithMessage("Role must be Owner, Admin, or Member.");
        RuleFor(request => request.Reason)
            .Must(value => string.IsNullOrWhiteSpace(value) || AuditEvent.TryNormalizeAuditReason(value, out _))
            .WithMessage("Reason must be a safe single-line value of at most 500 characters.");
    }
}
