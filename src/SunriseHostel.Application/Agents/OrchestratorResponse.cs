
namespace SunriseHostel.Application.Agents;

public sealed record OrchestratorResponse(
    bool Success,
    string SessionId,
    string Message,
    bool RequiresApproval = false,
    string? ApprovalId = null,
    string? SpecialistName = null,
    IReadOnlyList<string>? Participants = null);
