using SunriseHostel.Domain.Approval;

namespace SunriseHostel.Application.Approvals;

public interface IApprovalActionExecutor
{
    Task<string> ExecuteAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken = default);
}
