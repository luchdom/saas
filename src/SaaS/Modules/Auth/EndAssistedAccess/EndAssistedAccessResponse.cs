namespace SaaS.Modules.Auth.EndAssistedAccess;

public sealed record EndAssistedAccessResponse(Guid SessionId, string Status, DateTimeOffset? EndedAtUtc)
{
    public static EndAssistedAccessResponse FromSession(AssistedAccessSession session) =>
        new(session.Id, session.Status.ToString(), session.EndedAtUtc);
}
