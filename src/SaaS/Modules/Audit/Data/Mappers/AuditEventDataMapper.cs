using SaaS.Modules.Audit.Data.Entities;

namespace SaaS.Modules.Audit.Data.Mappers;

public static class AuditEventDataMapper
{
    public static AuditEventEntity ToEntity(AuditEvent model)
    {
        model.Validate();
        return new AuditEventEntity
        {
            Id = model.Id, ActorUserId = model.ActorUserId, TargetUserId = model.TargetUserId,
            TenantId = model.TenantId, Action = model.Action, Outcome = model.Outcome.ToString(),
            CorrelationId = model.CorrelationId, OccurredAtUtc = model.OccurredAtUtc,
            AssistedAccessSessionId = model.AssistedAccessSessionId, Reason = model.Reason,
            ExpiresAtUtc = model.ExpiresAtUtc, TargetMembershipId = model.TargetMembershipId,
            OldRole = model.OldRole, NewRole = model.NewRole
        };
    }

    public static AuditEvent ToModel(AuditEventEntity entity) => new(
        entity.Id,
        entity.ActorUserId,
        entity.TargetUserId,
        entity.TenantId,
        entity.Action,
        Enum.Parse<AuditOutcome>(entity.Outcome),
        entity.CorrelationId,
        entity.OccurredAtUtc,
        entity.AssistedAccessSessionId,
        entity.Reason,
        entity.ExpiresAtUtc,
        entity.TargetMembershipId,
        entity.OldRole,
        entity.NewRole);
}
