using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Orders.GetSaleRegister;

internal sealed record GetSaleRegisterQuery : IRequest<Result<SaleRegisterView>>;
