using MediatR;
using Microsoft.Extensions.Logging;

namespace TrueMarket.Payment.Application.Commands;

public sealed class RefundPaymentCommandHandler : IRequestHandler<RefundPaymentCommand, RefundPaymentResult>
{
    private readonly IPaymentRepository _repository;
    private readonly IPaymentGateway _gateway;
    private readonly ILogger<RefundPaymentCommandHandler> _logger;

    public RefundPaymentCommandHandler(IPaymentRepository repository, IPaymentGateway gateway,
        ILogger<RefundPaymentCommandHandler> logger)
    {
        _repository = repository;
        _gateway = gateway;
        _logger = logger;
    }

    public async Task<RefundPaymentResult> Handle(RefundPaymentCommand command, CancellationToken ct)
    {
        var payment = await _repository.GetByIdAsync(command.PaymentId, ct);
        if (payment is null)
            return new RefundPaymentResult(false, $"Payment {command.PaymentId} not found.");

        if (payment.PaymentIntentId is null)
            return new RefundPaymentResult(false, "Payment has no associated payment intent.");

        try
        {
            var refundId = await _gateway.RefundAsync(payment.PaymentIntentId, ct);
            payment.MarkRefunded(refundId);
            await _repository.UpdateAsync(payment, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Refunded payment {PaymentId}, refund={RefundId}", payment.Id, refundId);
            return new RefundPaymentResult(true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Refund failed for payment {PaymentId}", command.PaymentId);
            return new RefundPaymentResult(false, ex.Message);
        }
    }
}
