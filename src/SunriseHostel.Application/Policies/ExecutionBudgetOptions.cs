namespace SunriseHostel.Application.Policies;

public sealed record ExecutionBudgetOptions(
    int MaxModelCalls = 6,
    int MaxSpecialistCalls = 4,
    int MaxCallsPerTool = 2);
