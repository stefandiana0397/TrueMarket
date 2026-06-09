using Microsoft.EntityFrameworkCore;
using TrueMarket.Payment.Application.Commands;
using PaymentEntity = TrueMarket.Payment.Domain.Aggregates.Payment;

namespace TrueMarket.Payment.Infrastructure.Persistence;

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly PaymentDbContext _context;
    public PaymentRepository(PaymentDbContext context) => _context = context;

    public async Task AddAsync(PaymentEntity payment, CancellationToken ct = default) =>
        await _context.Payments.AddAsync(payment, ct);

    public Task<PaymentEntity?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _context.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task UpdateAsync(PaymentEntity payment, CancellationToken ct = default)
    {
        _context.Payments.Update(payment);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _context.SaveChangesAsync(ct);
}
