namespace SaaS.Modules.Orders;

internal sealed record SaleRegisterState(long LastTicketNumber, SaleDraft? Active, SaleDraft[] Parked);
