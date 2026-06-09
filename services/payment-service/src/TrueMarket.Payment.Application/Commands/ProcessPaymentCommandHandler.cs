using MediatR;
using Microsoft.Extensions.Logging;
using TrueMarket.Contracts.Events;
using PaymentEntity = TrueMarket.Payment.Domain.Aggregates.Payment;

namespace TrueMarket.Payment.Application.Commands;

public interface IPaymentRepository
{
    Task AddAsync(PaymentEntity payment, CancellationToken ct = default);
    Task<PaymentEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task UpdateAsync(PaymentEntity payment, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ChargeAsync(
        string paymentMethodId, decimal amount, string currency,
        string orderId, CancellationToken ct = default);
    Task<string> RefundAsync(string paymentIntentId, CancellationToken ct = default);
}

public sealed record PaymentGatewayResult(
    bool IsSuccess, string? PaymentIntentId, string? FailureCode, string? FailureMessage);

public interface IPaymentEventPublisher
{
    Task PublishAsync<T>(T evt, string topic, CancellationToken ct = default) where T : class;
}

public sealed class ProcessPaymentCommandHandler : IRequestHandler<ProcessPaymentCommand, ProcessPaymentResult>
{
    private readonly IPaymentRepository _repository;
    private readonly IPaymentGateway _gateway;
    private readonly IPaymentEventPublisher _publisher;
    private readonly ILogger<ProcessPaymentCommandHandler> _logger;

    public ProcessPaymentCommandHandler(
        IPaymentRepository repository,
        IPaymentGateway gateway,
        IPaymentEventPublisher publisher,
        ILogger<ProcessPaymentCommandHandler> logger)
    {
        _repository = repository;
        _gateway = gateway;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<ProcessPaymentResult> Handle(ProcessPaymentCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Processing payment for order {OrderId}, amount {Amount} {Currency}",
            command.OrderId, command.Amount, command.Currency);

        var payment = PaymentEntity.Create(command.OrderId, command.BuyerId, command.Amount, command.Currency);
        await _repository.AddAsync(payment, ct);
        await _repository.SaveChangesAsync(ct);

        // Create Stripe PaymentIntent and confirm it
        var gatewayResult = await _gateway.ChargeAsync(
            command.PaymentMethodId, command.Amount, command.Currency,
            command.OrderId.ToString(), ct);

        if (gatewayResult.IsSuccess)
        {
            payment.MarkProcessing(gatewayResult.PaymentIntentId!);
            payment.MarkSucceeded();
            await _repository.UpdateAsync(payment, ct);
            await _repository.SaveChangesAsync(ct);

            var evt = new PaymentSucceededEvent(
                payment.Id, command.OrderId, command.BuyerId,
                command.Amount, command.Currency,
                gatewayResult.PaymentIntentId!, "card", DateTime.UtcNow);

            await _publisher.PublishAsync(evt, "payment.succeeded", ct);

            _logger.LogInformation("Payment {PaymentId} succeeded for order {OrderId}", payment.Id, command.OrderId);
            return new ProcessPaymentResult(true, payment.Id, gatewayResult.PaymentIntentId, null);
        }
        else
        {
            payment.MarkFailed(gatewayResult.FailureCode!, gatewayResult.FailureMessage!);
            await _repository.UpdateAsync(payment, ct);
            await _repository.SaveChangesAsync(ct);

            var evt = new PaymentFailedEvent(
                payment.Id, command.OrderId, command.BuyerId,
                command.Amount, command.Currency,
                gatewayResult.FailureCode!, gatewayResult.FailureMessage!, DateTime.UtcNow);

            await _publisher.PublishAsync(evt, "payment.failed", ct);

            _logger.LogWarning("Payment {PaymentId} failed: {Code}", payment.Id, gatewayResult.FailureCode);
            return new ProcessPaymentResult(false, payment.Id, null, gatewayResult.FailureMessage);
        }
    }
}
