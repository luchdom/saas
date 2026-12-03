namespace SaaS.Modules.Auth.GetAssistedAccessTargets;

public sealed record GetAssistedAccessTargetsResponse(
    string UserId,
    string DisplayName,
    string PlatformRole,
    string TenantRole)
{
    public static IReadOnlyList<GetAssistedAccessTargetsResponse> FromItems(
        IReadOnlyList<AssistedAccessTarget> items) =>
        items.Select(item => new GetAssistedAccessTargetsResponse(
            item.UserId,
            item.DisplayName,
            item.PlatformRole.ToString(),
            item.TenantRole.ToString())).ToList();
}
