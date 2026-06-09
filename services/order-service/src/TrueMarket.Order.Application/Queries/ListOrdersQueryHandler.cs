using MediatR;
using TrueMarket.Order.Application.DTOs;
using TrueMarket.Order.Application.Interfaces;

namespace TrueMarket.Order.Application.Queries;

public sealed class ListOrdersQueryHandler : IRequestHandler<ListOrdersQuery, IReadOnlyList<OrderDto>>
{
    private readonly IOrderRepository _repository;

    public ListOrdersQueryHandler(IOrderRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<OrderDto>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var orders = await _repository.GetByBuyerIdAsync(request.BuyerId, page, pageSize, cancellationToken);

        return orders.Select(GetOrderQueryHandler.MapToDto).ToList().AsReadOnly();
    }
}
