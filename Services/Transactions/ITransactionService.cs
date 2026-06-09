using time_banking.Models.Dtos;

namespace time_banking.Services;

public interface ITransactionService
{
    Task CreateEscrowHold(string userId, int requestId, decimal hours, CancellationToken cancellationToken = default);
    Task RefundEscrow(string userId, int requestId, decimal hours, CancellationToken cancellationToken = default);
    Task CompleteTransfer(int requestId, CancellationToken cancellationToken = default);
    Task AdjustBalance(string userId, decimal hours, string description, CancellationToken cancellationToken = default);
    Task GrantInitialBonus(string userId, CancellationToken cancellationToken = default);
    Task<TransactionSearchResult> GetFilteredTransactions(TransactionSearchFilter filter, CancellationToken cancellationToken = default);
}
