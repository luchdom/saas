namespace SaaS.Modules.Orders.ApplySaleDraft;

internal enum SaleDraftOperation
{
    AddItem,
    ChangeQuantity,
    RemoveLine,
    SetCustomer,
    SetProvider,
    SetTip,
    SetTipRecipient,
    Clear,
    Park,
    Resume,
    Discard,
    ReviewTotals
}
