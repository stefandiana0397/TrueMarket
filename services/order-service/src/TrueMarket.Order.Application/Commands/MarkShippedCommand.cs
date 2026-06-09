using MediatR;

namespace TrueMarket.Order.Application.Commands;

public sealed record MarkShippedCommand(Guid OrderId) : IRequest<MarkShippedResult>;

public sealed record MarkShippedResult(bool IsSuccess, string? Error);
