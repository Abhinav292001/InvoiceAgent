using AgentLearn.Application.Persistence;
using AgentLearn.Domain.Entities;
using AgentLearn.Domain.Enums;
using AgentLearn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgentLearn.Infrastructure.Persistence;

public sealed class PaymentRepository(AgentLearnDbContext db) : IPaymentRepository
{
    public async Task SeedFromScenariosAsync(IReadOnlyList<IncomingPayment> payments, CancellationToken cancellationToken = default)
    {
        if (await db.IncomingPayments.AnyAsync(cancellationToken))
            return;

        foreach (var p in payments)
        {
            db.IncomingPayments.Add(new IncomingPaymentEntity
            {
                Id = p.Id,
                ScenarioId = p.ScenarioId,
                SenderName = p.SenderName,
                Amount = p.Amount,
                Currency = p.Currency,
                PaymentReference = p.PaymentReference,
                PayerId = p.PayerId,
                Status = p.Status,
                ReceivedAt = p.ReceivedAt
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<IncomingPayment>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await db.IncomingPayments.AsNoTracking().ToListAsync(cancellationToken);
        return items.OrderByDescending(p => p.ReceivedAt).Select(Map).ToList();
    }

    public async Task<IncomingPayment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var e = await db.IncomingPayments.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return e is null ? null : Map(e);
    }

    public async Task UpdateAsync(IncomingPayment payment, CancellationToken cancellationToken = default)
    {
        var e = await db.IncomingPayments.FirstOrDefaultAsync(p => p.Id == payment.Id, cancellationToken)
            ?? throw new InvalidOperationException("Payment not found.");
        e.Status = payment.Status;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static IncomingPayment Map(IncomingPaymentEntity e) => new()
    {
        Id = e.Id,
        ScenarioId = e.ScenarioId,
        SenderName = e.SenderName,
        Amount = e.Amount,
        Currency = e.Currency,
        PaymentReference = e.PaymentReference,
        PayerId = e.PayerId,
        Status = e.Status,
        ReceivedAt = e.ReceivedAt
    };
}
