using AgentLearn.Domain.Entities;

namespace AgentLearn.Application.Persistence;

public interface IPaymentRepository
{
    Task SeedFromScenariosAsync(IReadOnlyList<IncomingPayment> payments, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IncomingPayment>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IncomingPayment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpdateAsync(IncomingPayment payment, CancellationToken cancellationToken = default);
}
