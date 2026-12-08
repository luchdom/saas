using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using SaaS.Shared.Results;

namespace SaaS.Modules.Orders.ApplySaleDraft;

public sealed class ApplySaleDraftEndpoint(IMediator mediator) : Endpoint<ApplySaleDraftRequest, SaleRegisterResponse>
{
    public override void Configure()
    {
        Post("/api/pos/sale-drafts/commands");
        AuthSchemes(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        Options(builder => builder.WithMetadata(new RequestSizeLimitAttribute(4096)));
    }

    public override async Task HandleAsync(ApplySaleDraftRequest request, CancellationToken ct)
    {
        var command = new ApplySaleDraftCommand(request.CommandId, request.ExpectedVersion, request.Kind, request.CatalogItemId,
            request.LineId, request.CustomerId, request.StaffId, request.ParkedTicketId, request.Delta, request.TipMode, request.TipValue);
        await this.SendResultAsync(await mediator.Send(command, ct), SaleRegisterResponse.FromView, ct);
    }
}
