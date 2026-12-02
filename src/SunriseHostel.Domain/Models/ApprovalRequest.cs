
namespace SunriseHostel.Domain.Approval;

public sealed class ApprovalRequest
{
    public required string ApprovalId { get; init; }

    public required string SessionId { get; init; }

    public required string GuestId { get; init; }

    public required string Room { get; init; }

    public required ApprovalAction Action { get; init; }

    public required string Description { get; init; }

    // Serialized, trusted action data required for execution after approval.
    public string? PayloadJson { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? ResolvedAt { get; set; }

    public string? ExecutionMessage { get; set; }

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
}

public enum ApprovalAction
{
    CheckIn,
    CheckOut,
    PlaceKitchenOrder
}

public enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected,
    Expired
}
