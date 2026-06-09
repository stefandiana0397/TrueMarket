using MediatR;
using TrueMarket.Order.Application.DTOs;

namespace TrueMarket.Order.Application.Queries;

public sealed record ListOrdersQuery(
    Guid BuyerId,
    int Page = 1,
    int PageSize = 20
) : IRequest<IReadOnlyList<OrderDto>>;
