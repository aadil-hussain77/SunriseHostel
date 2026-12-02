using System.Collections.Concurrent;
using SunriseHostel.Application.Agents;
using SunriseHostel.Domain.Context;

namespace SunriseHostel.Infrastructure.Agents;

public sealed class InMemoryConversationContextStore : IConversationContextStore
{
    private readonly ConcurrentDictionary<string, ConversationContext> _sessions = new();

    public ConversationContext Create(GuestContext guestContext)
    {
        ArgumentNullException.ThrowIfNull(guestContext);

        var session = new ConversationContext(
            Guid.NewGuid().ToString("N"),
            guestContext);

        _sessions[session.SessionId] = session;
        return session;
    }

    public ConversationContext Get(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        return _sessions.TryGetValue(sessionId, out var session)
            ? session
            : throw new KeyNotFoundException(
                $"Conversation session '{sessionId}' was not found.");
    }
}
