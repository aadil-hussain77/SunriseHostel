
using SunriseHostel.Domain.Approval;
using SunriseHostel.Domain.Context;

namespace SunriseHostel.Application.Approvals;

public sealed class ApprovalService
{
    private readonly IApprovalRepository _repository;
    private readonly IApprovalActionExecutor _actionExecutor;
    private readonly ApprovalPolicy _approvalPolicy;
    private readonly TimeSpan _approvalLifetime;
    private readonly SemaphoreSlim _resolutionLock = new(1, 1);

    public ApprovalService(
        IApprovalRepository repository,
        IApprovalActionExecutor actionExecutor,
        ApprovalPolicy approvalPolicy,
        TimeSpan? approvalLifetime = null)
    {
        _repository = repository;
        _actionExecutor = actionExecutor;
        _approvalPolicy = approvalPolicy;
        _approvalLifetime = approvalLifetime ?? TimeSpan.FromMinutes(5);

        if (_approvalLifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(approvalLifetime),
                "Approval lifetime must be greater than zero.");
        }
    }

    public bool RequiresApproval(ApprovalAction action) =>
        _approvalPolicy.RequiresApproval(action);

    public async Task<string> ExecuteImmediatelyAsync(
        string sessionId,
        GuestContext context,
        ApprovalAction action,
        string description,
        string? payloadJson = null,
        CancellationToken cancellationToken = default)
    {
        var request = new ApprovalRequest
        {
            ApprovalId = $"immediate-{Guid.NewGuid():N}",
            SessionId = sessionId,
            GuestId = context.GuestId,
            Room = context.Room,
            Action = action,
            Description = description,
            PayloadJson = payloadJson,
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow,
            Status = ApprovalStatus.Approved
        };

        return await _actionExecutor.ExecuteAsync(
            request,
            cancellationToken);
    }

    public async Task<ApprovalRequest> CreatePendingAsync(
        string sessionId,
        GuestContext context,
        ApprovalAction action,
        string description,
        string? payloadJson = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(context.GuestId);
        ArgumentException.ThrowIfNullOrWhiteSpace(context.Room);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var now = DateTimeOffset.UtcNow;

        var request = new ApprovalRequest
        {
            ApprovalId = Guid.NewGuid().ToString("N"),
            SessionId = sessionId,
            GuestId = context.GuestId,
            Room = context.Room,
            Action = action,
            Description = description,
            PayloadJson = payloadJson,
            CreatedAt = now,
            ExpiresAt = now.Add(_approvalLifetime),
            Status = ApprovalStatus.Pending
        };

        return await _repository.CreateAsync(
            request,
            cancellationToken);
    }

    public async Task<ApprovalRequest> ResolveAsync(
        string approvalId,
        string sessionId,
        GuestContext context,
        bool approved,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(approvalId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        await _resolutionLock.WaitAsync(cancellationToken);

        try
        {
            var request = await _repository.GetByIdAsync(
                approvalId,
                cancellationToken);

            if (request is null)
            {
                throw new KeyNotFoundException(
                    "Approval request was not found.");
            }

            if (!string.Equals(
                    request.SessionId,
                    sessionId,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    request.GuestId,
                    context.GuestId,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    request.Room,
                    context.Room,
                    StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException(
                    "This approval request does not belong to the current guest session.");
            }

            if (request.Status != ApprovalStatus.Pending)
            {
                throw new InvalidOperationException(
                    $"Approval request is already {request.Status}.");
            }

            var now = DateTimeOffset.UtcNow;

            if (now >= request.ExpiresAt)
            {
                request.Status = ApprovalStatus.Expired;
                request.ResolvedAt = now;

                await _repository.UpdateAsync(
                    request,
                    cancellationToken);

                return request;
            }

            request.Status = approved
                ? ApprovalStatus.Approved
                : ApprovalStatus.Rejected;

            request.ResolvedAt = now;

            await _repository.UpdateAsync(
                request,
                cancellationToken);

            if (approved)
            {
                request.ExecutionMessage = await _actionExecutor.ExecuteAsync(
                    request,
                    cancellationToken);

                await _repository.UpdateAsync(
                    request,
                    cancellationToken);
            }

            return request;
        }
        finally
        {
            _resolutionLock.Release();
        }
    }
}
