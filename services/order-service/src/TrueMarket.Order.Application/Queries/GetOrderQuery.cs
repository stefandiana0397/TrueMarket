using MediatR;
using TrueMarket.Order.Application.DTOs;

namespace TrueMarket.Order.Application.Queries;

public sealed record GetOrderQuery(Guid OrderId, Guid RequestedByUserId) : IRequest<OrderDto?>;
