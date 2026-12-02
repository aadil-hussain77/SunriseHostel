
namespace SunriseHostel.Application.Policies;

public sealed class ExecutionBudget
{
    private readonly object _lock = new();

    private readonly Dictionary<string, int> _toolCalls =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _participants =
        new(StringComparer.OrdinalIgnoreCase);

    public ExecutionBudget(
        int maxModelCalls = 6,
        int maxSpecialistCalls = 4,
        int maxCallsPerTool = 2)
    {
        if (maxModelCalls < 0 ||
            maxSpecialistCalls < 0 ||
            maxCallsPerTool < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxModelCalls),
                "Execution limits cannot be negative.");
        }

        MaxModelCalls = maxModelCalls;
        MaxSpecialistCalls = maxSpecialistCalls;
        MaxCallsPerTool = maxCallsPerTool;
    }

    public int MaxModelCalls { get; }

    public int MaxSpecialistCalls { get; }

    public int MaxCallsPerTool { get; }

    public int ModelCalls { get; private set; }

    public int SpecialistCalls { get; private set; }

    public IReadOnlyList<string> Participants
    {
        get
        {
            lock (_lock)
            {
                return _participants.ToArray();
            }
        }
    }

    public void AddParticipant(string participant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(participant);

        lock (_lock)
        {
            _participants.Add(participant);
        }
    }

    public bool TryConsumeModelCall()
    {
        lock (_lock)
        {
            if (ModelCalls >= MaxModelCalls)
                return false;

            ModelCalls++;
            return true;
        }
    }

    public bool TryConsumeSpecialistCall()
    {
        lock (_lock)
        {
            if (SpecialistCalls >= MaxSpecialistCalls)
                return false;

            SpecialistCalls++;
            return true;
        }
    }

    public bool TryConsumeToolCall(string toolName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);

        lock (_lock)
        {
            var currentCount = _toolCalls.GetValueOrDefault(toolName);

            if (currentCount >= MaxCallsPerTool)
                return false;

            _toolCalls[toolName] = currentCount + 1;
            return true;
        }
    }

    public int GetToolCallCount(string toolName)
    {
        lock (_lock)
        {
            return _toolCalls.GetValueOrDefault(toolName);
        }
    }

    public string LimitMessage(string operation) =>
        $"I could not complete the request because the {operation} execution limit was reached. " +
        "Please start a new request.";
}
