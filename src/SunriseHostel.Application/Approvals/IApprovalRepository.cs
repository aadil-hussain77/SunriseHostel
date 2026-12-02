
using SunriseHostel.Domain.Approval;

namespace SunriseHostel.Application.Approvals;

public interface IApprovalRepository
{
    Task<ApprovalRequest> CreateAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken = default);

    Task<ApprovalRequest?> GetByIdAsync(
        string approvalId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken = default);
}
