using Ardalis.Result;
using MediatR;

namespace SaaS.Modules.Tenants.GetPosShop;

public sealed record GetPosShopQuery : IRequest<Result<PosShop>>;
