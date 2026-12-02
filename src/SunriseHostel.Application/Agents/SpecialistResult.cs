namespace SunriseHostel.Application.Agents;

public sealed record SpecialistResult(
    bool Success,
    string Message,
    bool RequiresApproval = false,
    string? ApprovalId = null,
    string? SpecialistName = null);