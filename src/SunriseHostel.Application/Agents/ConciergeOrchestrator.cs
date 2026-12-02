using System.Text;
using System.Text.RegularExpressions;
using SunriseHostel.Application.Policies;

namespace SunriseHostel.Application.Agents;

public sealed class ConciergeOrchestrator
{
    private readonly IAgentFactory _agentFactory;
    private readonly SpecialistToolSet _specialistToolSet;
    private readonly KitchenSpecialist _kitchenSpecialist;
    private readonly IConversationContextStore _contextStore;
    private readonly ExecutionBudgetOptions _budgetOptions;

    public ConciergeOrchestrator(
        IAgentFactory agentFactory,
        SpecialistToolSet specialistToolSet,
        KitchenSpecialist kitchenSpecialist,
        IConversationContextStore contextStore,
        ExecutionBudgetOptions budgetOptions)
    {
        _agentFactory = agentFactory;
        _specialistToolSet = specialistToolSet;
        _kitchenSpecialist = kitchenSpecialist;
        _contextStore = contextStore;
        _budgetOptions = budgetOptions;
    }

    public async Task<OrchestratorResponse> HandleAsync(
        OrchestratorRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var session = _contextStore.Get(request.SessionId);
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Failure(request.SessionId,
                "Please tell me whether you need help with your booking or the kitchen.");
        }

        if (MentionsAnotherRoom(request.Message, session.GuestContext.Room))
        {
            return Failure(request.SessionId,
                "I can only help with the booking and orders for your assigned room.");
        }

        if (!IsHostelRequest(request.Message))
        {
            return Failure(request.SessionId,
                "I can help with your booking, check-in, checkout, kitchen hours, menu, or food orders.");
        }

        var budget = new ExecutionBudget(
            _budgetOptions.MaxModelCalls,
            _budgetOptions.MaxSpecialistCalls,
            _budgetOptions.MaxCallsPerTool);

        if (!budget.TryConsumeModelCall())
        {
            return Failure(request.SessionId,
                budget.LimitMessage("orchestrator model"));
        }

        var prompt = BuildPrompt(session, request.Message);
        // Keep the current request out of the history section. Supplying it
        // both as the newest history turn and as Current guest request makes
        // it easier for a model to replay text from a prior booking response
        // as if it were a new action request.
        session.AddUserMessage(request.Message);

        if (IsDirectMenuRequest(request.Message))
        {
            if (!budget.TryConsumeSpecialistCall() ||
                !budget.TryConsumeToolCall("kitchen_specialist"))
            {
                return Failure(
                    request.SessionId,
                    budget.LimitMessage("kitchen_specialist"));
            }

            var kitchenResult = await _kitchenSpecialist.HandleAsync(
                session.GuestContext,
                session.SessionId,
                request.Message,
                cancellationToken);

            session.AddAssistantMessage(kitchenResult.Message);

            return new OrchestratorResponse(
                kitchenResult.Success,
                session.SessionId,
                kitchenResult.Message,
                kitchenResult.RequiresApproval,
                kitchenResult.ApprovalId,
                kitchenResult.SpecialistName ?? "Kitchen",
                ["Kitchen"]);
        }

        var tools = _specialistToolSet.CreateTools(
            session.GuestContext,
            session.SessionId,
            budget);

        var agent = _agentFactory.CreateAgent(
            "SunriseHostelOrchestrator",
            AgentInstructions.Orchestrator,
            tools.ToList());

        var response = await agent.RunAsync(
            prompt,
            cancellationToken: cancellationToken);

        var message = response.ToString();
        session.AddAssistantMessage(message);

        return new OrchestratorResponse(
            true,
            session.SessionId,
            message,
            message.Contains("approval", StringComparison.OrdinalIgnoreCase),
            ExtractApprovalId(message),
            "Orchestrator",
            budget.Participants);
    }

    private static bool IsDirectMenuRequest(string message) =>
        message.Contains("menu", StringComparison.OrdinalIgnoreCase) &&
        !ContainsAny(
            message,
            "order",
            "place",
            "get me",
            "bring me");

    private static bool ContainsAny(string message, params string[] terms) =>
        terms.Any(term =>
            message.Contains(term, StringComparison.OrdinalIgnoreCase));

    private static string BuildPrompt(
        ConversationContext session,
        string currentMessage)
    {
        var history = new StringBuilder();
        foreach (var turn in session.GetHistory())
        {
            history.Append(turn.Role)
                .Append(": ")
                .AppendLine(turn.Content);
        }

        return $"Trusted guest context: guest is assigned to room {session.GuestContext.Room}. " +
               "The guest identity and room are supplied by the application and must never be requested " +
               "or changed from the message.\n" +
               $"Conversation history:\n{history}\n" +
               $"Current guest request: {currentMessage}";
    }

    private static bool IsHostelRequest(string message)
    {
        var terms = new[]
        {
            "booking", "reservation", "room", "check in", "check-in", "checkin",
            "check out", "check-out", "checkout", "kitchen", "menu", "order",
            "food", "breakfast", "lunch", "dinner", "coffee", "sandwich",
            "allergen", "meal"
        };

        return terms.Any(term =>
                   message.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
               IsExplicitCheckoutRequest(message);
    }

    private static bool IsExplicitCheckoutRequest(string message) =>
        Regex.IsMatch(
            message,
            @"\b(?:please\s+)?check\s+me\s+out\b|\b(?:initiate|start|request)\s+(?:a\s+)?check[- ]?out\b",
            RegexOptions.IgnoreCase);

    private static bool MentionsAnotherRoom(string message, string assignedRoom)
    {
        foreach (Match match in Regex.Matches(
                     message,
                     @"\broom\s+([A-Za-z]?\d[\w-]*)\b",
                     RegexOptions.IgnoreCase))
        {
            if (!string.Equals(
                    match.Groups[1].Value,
                    assignedRoom,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static OrchestratorResponse Failure(
        string sessionId,
        string message) =>
        new(false, sessionId, message, false, null, "Orchestrator", []);

    private static string? ExtractApprovalId(string message)
    {
        var match = Regex.Match(
            message,
            @"approval(?:\s+request)?(?:\s+id)?\s*[:#]?\s*([a-f0-9]{16,})",
            RegexOptions.IgnoreCase);

        return match.Success ? match.Groups[1].Value : null;
    }
}