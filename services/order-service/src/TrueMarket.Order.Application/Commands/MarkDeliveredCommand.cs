using MediatR;

namespace TrueMarket.Order.Application.Commands;

public sealed record MarkDeliveredCommand(Guid OrderId) : IRequest<MarkDeliveredResult>;

public sealed record MarkDeliveredResult(bool IsSuccess, string? Error);
