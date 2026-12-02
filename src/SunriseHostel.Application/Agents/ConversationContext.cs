using SunriseHostel.Domain.Context;

namespace SunriseHostel.Application.Agents;

public sealed class ConversationContext
{
    private readonly object _lock = new();
    private readonly List<ConversationTurn> _turns = [];

    public ConversationContext(
        string sessionId,
        GuestContext guestContext,
        int maxTurns = 20)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentNullException.ThrowIfNull(guestContext);

        if (maxTurns <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTurns));
        }

        SessionId = sessionId;
        GuestContext = guestContext;
        MaxTurns = maxTurns;
    }

    public string SessionId { get; }

    public GuestContext GuestContext { get; }

    public int MaxTurns { get; }

    public IReadOnlyList<ConversationTurn> GetHistory()
    {
        lock (_lock)
        {
            return _turns.ToArray();
        }
    }

    public void AddUserMessage(string message) => Add("user", message);

    public void AddAssistantMessage(string message) => Add("assistant", message);

    private void Add(string role, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        lock (_lock)
        {
            _turns.Add(new ConversationTurn(role, message, DateTimeOffset.UtcNow));

            while (_turns.Count > MaxTurns)
            {
                _turns.RemoveAt(0);
            }
        }
    }
}

public sealed record ConversationTurn(
    string Role,
    string Content,
    DateTimeOffset CreatedAt);
