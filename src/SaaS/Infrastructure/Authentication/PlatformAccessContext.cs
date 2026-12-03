namespace SaaS.Infrastructure.Authentication;

public sealed record PlatformAccessContext(
    string ActorUserId,
    string EffectiveUserId,
    PlatformRole ActorRole,
    PlatformRole EffectiveRole,
    Guid? AssistedAccessSessionId = null,
    Guid? AssistedTenantId = null)
{
    public PlatformAccessContext(string userId, PlatformRole role)
        : this(userId, userId, role, role)
    {
    }

    public string UserId => EffectiveUserId;
    public PlatformRole Role => EffectiveRole;
    public bool IsAssisted => AssistedAccessSessionId.HasValue && AssistedTenantId.HasValue;
}

public interface IAssistedAccessContextActivator
{
    bool TryActivate(PlatformAccessContext context);
}
