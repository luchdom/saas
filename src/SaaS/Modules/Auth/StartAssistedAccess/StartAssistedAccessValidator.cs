using FastEndpoints;
using FluentValidation;
using SaaS.Modules.Audit;
using SaaS.Shared.Configuration;

namespace SaaS.Modules.Auth.StartAssistedAccess;

public sealed class StartAssistedAccessValidator : Validator<StartAssistedAccessRequest>
{
    public StartAssistedAccessValidator()
    {
        RuleFor(request => request.TenantId).NotEmpty();
        RuleFor(request => request.TargetUserId)
            .NotEmpty()
            .MaximumLength(AuditEvent.UserIdMaximumLength)
            .Must(AuditEvent.IsSafeInternalUserId)
            .WithMessage("Target user ID must be a bounded internal identifier.");
        RuleFor(request => request.Reason)
            .NotEmpty()
            .MinimumLength(AuditEvent.AssistedAccessReasonMinimumLength)
            .MaximumLength(AuditEvent.AssistedAccessReasonMaximumLength)
            .Must(reason => reason is not null && !reason.Any(char.IsControl))
            .WithMessage("Reason must be a safe single-line value.");
        RuleFor(request => request.DurationMinutes)
            .InclusiveBetween(1, AuthenticationOptions.AssistedAccessHardMaximumMinutes)
            .When(request => request.DurationMinutes.HasValue);
    }
}
