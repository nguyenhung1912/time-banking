using time_banking.Models;
using time_banking.Models.Dtos;

namespace time_banking.Services;

public interface IRequestService
{
    Task<ServiceRequest> CreateRequest(string creatorId, int categoryId, string title, string description, string contactPhone, string address, decimal requiredHours, CancellationToken cancellationToken = default);
    Task AcceptRequest(int requestId, string helperId, byte[] rowVersion, CancellationToken cancellationToken = default);
    Task ReportCompletion(int requestId, string helperId, CancellationToken cancellationToken = default);
    Task ConfirmCompletion(int requestId, string creatorId, CancellationToken cancellationToken = default);
    Task CancelRequest(int requestId, string userId, CancellationToken cancellationToken = default);
    // cancel task
    Task WithdrawRequest(int requestId, string helperId, CancellationToken cancellationToken = default);
    Task RemoveRequestAsync(int requestId, string reason, CancellationToken cancellationToken = default);
    Task<ServiceRequest> GetRequestDetails(int requestId, CancellationToken cancellationToken = default);
    Task<RequestSearchResult> GetFilteredRequests(RequestSearchFilter filter, CancellationToken cancellationToken = default);
}
