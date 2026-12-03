namespace SaaS.Modules.Memberships;

public sealed record MembershipAccountSearchResult(IReadOnlyList<string> UserIds, bool Truncated);
