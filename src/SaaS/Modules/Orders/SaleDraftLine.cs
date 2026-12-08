using SaaS.Modules.Catalog;
using SaaS.Modules.Staff;

namespace SaaS.Modules.Orders;

internal sealed record SaleDraftLine(
    Guid Id,
    Guid CatalogItemId,
    CatalogItemType Type,
    string Name,
    int Quantity,
    SaleLinePrice Price,
    StaffPickerEntry? Provider,
    bool Available);
