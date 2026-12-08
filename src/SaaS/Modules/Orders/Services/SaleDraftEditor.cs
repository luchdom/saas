using Ardalis.Result;
using SaaS.Modules.Catalog;
using SaaS.Modules.Orders.ApplySaleDraft;
using SaaS.Modules.Tenants;

namespace SaaS.Modules.Orders.Services;

internal sealed class SaleDraftEditor(SalePeopleReader peopleReader, SalePricing pricing, TimeProvider clock)
{
    public async Task<Result<SaleRegisterChange>> EditAsync(
        PosShop shop, SaleRegister register, SaleDraftOperation operation, ApplySaleDraftCommand command,
        CancellationToken cancellationToken)
    {
        var state = register.State;
        var parked = operation is SaleDraftOperation.Resume or SaleDraftOperation.Discard
            ? state.Parked.SingleOrDefault(ticket => ticket.Id == command.ParkedTicketId)
            : null;
        if (operation is SaleDraftOperation.Resume or SaleDraftOperation.Discard && parked is null)
            return Result<SaleRegisterChange>.NotFound();

        var people = await peopleReader.ReadAsync(shop.TenantId, state,
            operation == SaleDraftOperation.Resume ? parked : null, command.CustomerId, command.StaffId, cancellationToken);
        var activeDetached = false;
        var active = state.Active is { } draft ? people.Refresh(draft, out activeDetached) : null;
        var refreshActiveProjection = false;
        switch (operation)
        {
            case SaleDraftOperation.Clear:
                state = state with { Active = null };
                break;
            case SaleDraftOperation.Park:
                if (active is not { Lines.Length: > 0 })
                    return SaleDraftRules.Invalid<SaleRegisterChange>("active", "Add an item before parking the sale.");
                if (state.Parked.Length >= SaleDraftRules.MaximumParkedCount)
                    return SaleDraftRules.Invalid<SaleRegisterChange>("parked", "Resume or discard a parked sale before parking another.");
                state = state with { Active = null, Parked = [Park(active), .. state.Parked] };
                break;
            case SaleDraftOperation.Resume:
                var resumed = people.Refresh(parked!, out var resumedDetached) with { ParkedAtUtc = null };
                activeDetached |= resumedDetached;
                var remaining = state.Parked.Where(ticket => ticket.Id != resumed.Id).ToArray();
                var repriced = await pricing.RepriceAsync(shop, resumed, cancellationToken);
                state = state with
                {
                    Active = await ApplyTipDefaultAsync(shop, resumed, repriced, cancellationToken),
                    Parked = active is { Lines.Length: > 0 } ? [Park(active), .. remaining] : remaining
                };
                break;
            case SaleDraftOperation.Discard:
                state = state with { Parked = state.Parked.Where(ticket => ticket.Id != parked!.Id).ToArray() };
                refreshActiveProjection = true;
                break;
            default:
                if (active is null && operation is not (SaleDraftOperation.AddItem or SaleDraftOperation.SetCustomer))
                    return SaleDraftRules.Invalid<SaleRegisterChange>("active", "Add an item or select a customer to start a sale.");

                var ticket = active ?? new SaleDraft(Guid.NewGuid(), state.LastTicketNumber + 1, null, shop.PricesIncludeTax,
                    null, [], SaleTipSelection.None);
                var edit = await EditActiveAsync(shop, ticket, people, operation, command, cancellationToken);
                if (!edit.IsSuccess)
                    return edit.Map<SaleDraft, SaleRegisterChange>(_ => throw new InvalidOperationException("An unsuccessful edit cannot change the register."));

                state = state with
                {
                    Active = await ApplyTipDefaultAsync(shop, ticket, edit.Value.NormalizeTip(), cancellationToken),
                    LastTicketNumber = Math.Max(state.LastTicketNumber, ticket.TicketNumber)
                };
                break;
        }

        var projection = people.Project(register with { State = state }, activeDetached, refreshActiveProjection);
        return Result<SaleRegisterChange>.Success(new(state, projection.Register.State, projection.PeopleDetached));
    }

    private SaleDraft Park(SaleDraft draft) => draft with { ParkedAtUtc = clock.GetUtcNow() };

    private async Task<Result<SaleDraft>> EditActiveAsync(
        PosShop shop, SaleDraft draft, SalePeople people, SaleDraftOperation operation, ApplySaleDraftCommand command,
        CancellationToken cancellationToken)
    {
        var line = command.LineId is { } lineId ? draft.Lines.SingleOrDefault(line => line.Id == lineId) : null;
        switch (operation)
        {
            case SaleDraftOperation.AddItem:
                return await AddItemAsync(shop, draft, command.CatalogItemId!.Value, cancellationToken);
            case SaleDraftOperation.ChangeQuantity:
                return await ChangeQuantityAsync(shop, draft, line, command.Delta!.Value, cancellationToken);
            case SaleDraftOperation.RemoveLine:
                return line is null ? Result<SaleDraft>.NotFound() : ReplaceLine(draft, line.Id, null);
            case SaleDraftOperation.SetCustomer:
                var customer = people.Customer(command.CustomerId);
                return command.CustomerId.HasValue && customer is null
                    ? Result<SaleDraft>.NotFound()
                    : Result<SaleDraft>.Success(draft with { Customer = customer });
            case SaleDraftOperation.SetProvider:
                if (line is not { Type: CatalogItemType.Service })
                    return Result<SaleDraft>.NotFound();
                var provider = people.Provider(command.StaffId);
                return command.StaffId.HasValue && provider is null
                    ? Result<SaleDraft>.NotFound()
                    : ReplaceLine(draft, line.Id, line with { Provider = provider });
            case SaleDraftOperation.SetTip:
                return ChangeTip(draft, command.TipMode!, command.TipValue ?? 0m);
            case SaleDraftOperation.SetTipRecipient:
                if (draft.TipAmount <= 0m)
                    return SaleDraftRules.Invalid<SaleDraft>("tip", "Add a tip before assigning its recipient.");
                var recipient = people.Provider(command.StaffId);
                return command.StaffId.HasValue && recipient is null
                    ? Result<SaleDraft>.NotFound()
                    : Result<SaleDraft>.Success(draft with { Tip = draft.Tip with { Recipient = recipient }});
            case SaleDraftOperation.ReviewTotals:
                return draft.Lines.Length == 0
                    ? SaleDraftRules.Invalid<SaleDraft>("active", "Add an item before reviewing the total.")
                    : Result<SaleDraft>.Success(await pricing.RepriceAsync(shop, draft, cancellationToken));
            default:
                throw new ArgumentOutOfRangeException(nameof(operation));
        }
    }

    private async Task<Result<SaleDraft>> AddItemAsync(
        PosShop shop, SaleDraft draft, Guid itemId, CancellationToken cancellationToken)
    {
        var item = await pricing.GetItemAsync(shop, itemId, cancellationToken);
        if (item is null)
            return Result<SaleDraft>.NotFound();
        var price = SaleLinePrice.FromCatalog(item, shop.PricesIncludeTax);
        if (price is null)
            return SaleDraftRules.Invalid<SaleDraft>("catalogItemId", "This item cannot be sold. Check its availability and tax rate.");

        var existing = item.Type == CatalogItemType.Product
            ? draft.Lines.SingleOrDefault(line => line.Type == CatalogItemType.Product && line.CatalogItemId == itemId)
            : null;
        if (existing is not null)
        {
            if (!existing.Available)
                return SaleDraftRules.Invalid<SaleDraft>("catalogItemId", "Review the sale to update the item's availability.");
            return Increment(draft, existing);
        }

        if (draft.Lines.Length >= SaleDraftRules.MaximumLineCount)
            return SaleDraftRules.Invalid<SaleDraft>("catalogItemId", "This sale has reached its line limit.");

        var provider = item.Type == CatalogItemType.Service
            ? await peopleReader.GetDefaultProviderAsync(shop.TenantId, draft, cancellationToken)
            : null;
        return Result<SaleDraft>.Success(draft with
        {
            Lines = [.. draft.Lines, new(Guid.NewGuid(), item.Id, item.Type, item.Name, 1, price, provider, true)]
        });
    }

    private async Task<Result<SaleDraft>> ChangeQuantityAsync(
        PosShop shop, SaleDraft draft, SaleDraftLine? line, int delta, CancellationToken cancellationToken)
    {
        if (line is not { Type: CatalogItemType.Product })
            return Result<SaleDraft>.NotFound();
        if (delta == -1)
            return ReplaceLine(draft, line.Id, line.Quantity == 1 ? null : line with { Quantity = line.Quantity - 1 });

        var item = await pricing.GetItemAsync(shop, line.CatalogItemId, cancellationToken);
        return line.Available && item?.Type == CatalogItemType.Product && SaleLinePrice.FromCatalog(item, shop.PricesIncludeTax) is not null
            ? Increment(draft, line)
            : SaleDraftRules.Invalid<SaleDraft>("lineId", "This item is no longer available. Review the sale or remove it.");
    }

    private static Result<SaleDraft> ChangeTip(SaleDraft draft, string mode, decimal value)
    {
        if (draft.Lines.Length == 0)
            return SaleDraftRules.Invalid<SaleDraft>("tip", "Add an item before tipping.");
        if (mode == "none" || value == 0m || mode == "percent" && draft.Tip.Mode == mode && draft.Tip.Value == value)
            return Result<SaleDraft>.Success(draft with { Tip = SaleTipSelection.None });

        return Result<SaleDraft>.Success(draft with { Tip = new(mode, value, draft.Tip.Recipient) });
    }

    private async Task<SaleDraft> ApplyTipDefaultAsync(
        PosShop shop, SaleDraft previous, SaleDraft updated, CancellationToken cancellationToken)
    {
        if (previous.TipAmount > 0m || updated.TipAmount == 0m || updated.Tip.Recipient is not null)
            return updated;

        var provider = await peopleReader.GetDefaultProviderAsync(shop.TenantId, updated, cancellationToken);
        return updated with { Tip = updated.Tip with { Recipient = provider } };
    }

    private static Result<SaleDraft> Increment(SaleDraft draft, SaleDraftLine line) =>
        line.Quantity < SaleDraftRules.MaximumQuantity
            ? ReplaceLine(draft, line.Id, line with { Quantity = line.Quantity + 1 })
            : SaleDraftRules.Invalid<SaleDraft>("lineId", "This item has reached its quantity limit.");

    private static Result<SaleDraft> ReplaceLine(SaleDraft draft, Guid lineId, SaleDraftLine? replacement) =>
        Result<SaleDraft>.Success(draft with
        {
            Lines = replacement is null
                ? draft.Lines.Where(candidate => candidate.Id != lineId).ToArray()
                : draft.Lines.Select(candidate => candidate.Id == lineId ? replacement : candidate).ToArray()
        });
}
