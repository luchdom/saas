using FastEndpoints;
using MediatR;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Audit.ListAssistedAccessAuditHistory;

public sealed class ListAssistedAccessAuditHistoryEndpoint(IMediator mediator)
    : Endpoint<ListAssistedAccessAuditHistoryRequest, AssistedAccessAuditHistoryResponse>
{
    public override void Configure()
    {
        Get("/api/assisted-access/audit-history");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
    }

    public override async Task HandleAsync(ListAssistedAccessAuditHistoryRequest req, CancellationToken ct) =>
        await this.SendResultAsync(await mediator.Send(new ListAssistedAccessAuditHistoryQuery(req), ct),
            static response => response, ct);
}
