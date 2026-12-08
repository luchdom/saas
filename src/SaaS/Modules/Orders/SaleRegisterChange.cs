namespace SaaS.Modules.Orders;

internal sealed record SaleRegisterChange(SaleRegisterState State, SaleRegisterState Projection, bool PeopleDetached);
