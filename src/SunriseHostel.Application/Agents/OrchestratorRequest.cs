using SunriseHostel.Domain.Context;

namespace SunriseHostel.Application.Agents;

public sealed record OrchestratorRequest(
    string SessionId,
    GuestContext GuestContext,
    string Message,
    IReadOnlyList<ConversationTurn>? History = null);
