using SunriseHostel.Domain.Approval;

namespace SunriseHostel.Application.Approvals;

public sealed class ApprovalPolicy
{
    private readonly IReadOnlySet<ApprovalAction> _requiredActions;

    public ApprovalPolicy(IEnumerable<ApprovalAction> requiredActions)
    {
        _requiredActions = requiredActions.ToHashSet();
    }

    public bool RequiresApproval(ApprovalAction action) =>
        _requiredActions.Contains(action);
}
