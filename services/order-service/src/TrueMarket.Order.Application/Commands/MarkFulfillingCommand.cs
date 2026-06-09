using MediatR;

namespace TrueMarket.Order.Application.Commands;

public sealed record MarkFulfillingCommand(Guid OrderId) : IRequest<MarkFulfillingResult>;

public sealed record MarkFulfillingResult(bool IsSuccess, string? Error);
