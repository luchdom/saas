using System.Text.Json.Serialization;

namespace SaaS.Modules.Orders;

public sealed record SaleRegisterResponse(
    long Version,
    SaleDraftResponse? Active,
    IReadOnlyList<ParkedSaleResponse> Parked,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? AppliedVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool PeopleDetached)
{
    internal static SaleRegisterResponse FromView(SaleRegisterView view)
    {
        var state = view.Register.State;
        return new(view.Register.Version,
            state.Active is { } active ? SaleDraftResponse.FromDraft(active) : null,
            state.Parked.Select(ParkedSaleResponse.FromDraft).ToArray(), view.AppliedVersion, view.PeopleDetached);
    }
}
