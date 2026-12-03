namespace SaaS.Modules.Auth.StartAssistedAccess;

public sealed record StartAssistedAccessResponse(
    Guid SessionId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    string Status)
{
    public static StartAssistedAccessResponse FromSession(AssistedAccessSession session) =>
        new(session.Id, session.CreatedAtUtc, session.ExpiresAtUtc, session.Status.ToString());
}
