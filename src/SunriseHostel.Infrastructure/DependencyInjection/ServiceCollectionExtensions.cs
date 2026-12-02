
using Microsoft.Extensions.DependencyInjection;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Application.Agents;
using SunriseHostel.Application.Mcp;
using SunriseHostel.Application.Policies;
using Microsoft.Extensions.Configuration;
using SunriseHostel.Domain.Approval;
using SunriseHostel.Infrastructure.Agents;
using SunriseHostel.Infrastructure.Approvals;
using SunriseHostel.Infrastructure.Mcp;
using SunriseHostel.Infrastructure.Repositories;
using SunriseHostel.Infrastructure.Services;

namespace SunriseHostel.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSunriseHostelInfrastructure(
        this IServiceCollection services,
        string? dataDirectory = null)
    {
        services.AddSingleton<IBookingRepository>(
            _ => new BookingRepository(dataDirectory));

        services.AddSingleton<IMenuRepository>(
            _ => new MenuRepository(dataDirectory));

        services.AddSingleton<IKitchenHoursRepository>(
            _ => new KitchenHoursRepository(dataDirectory));

        services.AddSingleton<BookingService>();
        services.AddSingleton<KitchenService>();

        services.AddSingleton<IApprovalRepository, InMemoryApprovalRepository>();
        services.AddSingleton<IApprovalActionExecutor, InMemoryApprovalActionExecutor>();
        services.AddSingleton(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var actions = configuration
                .GetSection("Approval:RequiredActions")
                .GetChildren()
                .Select(item => item.Value)
                .Where(value => Enum.TryParse<ApprovalAction>(
                    value,
                    true,
                    out _))
                .Select(value => Enum.Parse<ApprovalAction>(value!, true));

            return new ApprovalPolicy(actions);
        });
        services.AddSingleton<ApprovalService>();
        services.AddSingleton<BookingSpecialist>();
        services.AddSingleton<KitchenSpecialist>();
        services.AddSingleton<SpecialistToolSet>();
        services.AddSingleton<IConversationContextStore, InMemoryConversationContextStore>();
        services.AddSingleton<ConciergeOrchestrator>();
        services.AddSingleton<IAgentFactory, FoundryAgentFactory>();
        services.AddSingleton(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();

            return new ExecutionBudgetOptions(
                ParseInt(configuration["ExecutionBudget:MaxModelCalls"], 6),
                ParseInt(configuration["ExecutionBudget:MaxSpecialistCalls"], 4),
                ParseInt(configuration["ExecutionBudget:MaxCallsPerTool"], 2));
        });
        return services;
    }

    private static int ParseInt(string? value, int fallback) =>
        int.TryParse(value, out var result) ? result : fallback;

    public static IServiceCollection AddSunriseHostelMcpClients(
        this IServiceCollection services,
        string serverProjectPath,
        string dataDirectory)
    {
        services.AddSingleton(
            _ => new McpConnectionManager(serverProjectPath, dataDirectory));

        services.AddSingleton<IBookingMcpClient, BookingMcpClient>();
        services.AddSingleton<IKitchenMcpClient, KitchenMcpClient>();

        return services;
    }
}
