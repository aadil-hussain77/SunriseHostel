
using System.Collections.Concurrent;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Domain.Approval;

namespace SunriseHostel.Infrastructure.Approvals;

public sealed class InMemoryApprovalRepository : IApprovalRepository
{
    private readonly ConcurrentDictionary<string, ApprovalRequest> _approvals =
        new(StringComparer.OrdinalIgnoreCase);

    public Task<ApprovalRequest> CreateAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = Copy(request);

        if (!_approvals.TryAdd(snapshot.ApprovalId, snapshot))
        {
            throw new InvalidOperationException(
                $"Approval '{snapshot.ApprovalId}' already exists.");
        }

        return Task.FromResult(Copy(snapshot));
    }

    public Task<ApprovalRequest?> GetByIdAsync(
        string approvalId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var approval = _approvals.TryGetValue(
            approvalId,
            out var stored)
                ? Copy(stored)
                : null;

        return Task.FromResult(approval);
    }

    public Task UpdateAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_approvals.ContainsKey(request.ApprovalId))
        {
            throw new KeyNotFoundException(
                $"Approval '{request.ApprovalId}' was not found.");
        }

        _approvals[request.ApprovalId] = Copy(request);

        return Task.CompletedTask;
    }

    private static ApprovalRequest Copy(ApprovalRequest source)
    {
        return new ApprovalRequest
        {
            ApprovalId = source.ApprovalId,
            SessionId = source.SessionId,
            GuestId = source.GuestId,
            Room = source.Room,
            Action = source.Action,
            Description = source.Description,
            PayloadJson = source.PayloadJson,
            CreatedAt = source.CreatedAt,
            ExpiresAt = source.ExpiresAt,
            ResolvedAt = source.ResolvedAt,
            ExecutionMessage = source.ExecutionMessage,
            Status = source.Status
        };
    }
}
