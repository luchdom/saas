namespace SaaS.Modules.Orders;

internal sealed record SaleRegisterView(SaleRegister Register, bool PeopleDetached, long? AppliedVersion = null);
