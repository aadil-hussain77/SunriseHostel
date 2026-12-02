
using System.Text.Json;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Application.Mcp;
using SunriseHostel.Domain.Approval;
using SunriseHostel.Domain.Context;

namespace SunriseHostel.Application.Agents;

public sealed class KitchenSpecialist
{
    private readonly IKitchenMcpClient _kitchenClient;
    private readonly ApprovalService _approvalService;

    public KitchenSpecialist(
        IKitchenMcpClient kitchenClient,
        ApprovalService approvalService)
    {
        _kitchenClient = kitchenClient;
        _approvalService = approvalService;
    }

    public async Task<SpecialistResult> HandleAsync(
        GuestContext context,
        string sessionId,
        string instruction,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instruction))
        {
            return new SpecialistResult(
                false,
                "Please tell me what you would like to know or order.",
                SpecialistName: "Kitchen");
        }

        var normalized = instruction.Trim();

        var status = await _kitchenClient.GetKitchenStatusAsync(
            cancellationToken);

        var isOrderRequest = IsOrderRequest(normalized);

        if (!isOrderRequest)
        {
            return CreateStatusResult(status);
        }

        if (!status.IsOpen)
        {
            return new SpecialistResult(
                false,
                "Sorry, the kitchen is currently closed. " +
                "You can check the menu and kitchen hours.",
                SpecialistName: "Kitchen");
        }

        if (status.Menu.Count == 0)
        {
            return new SpecialistResult(
                false,
                "The menu is currently unavailable.",
                SpecialistName: "Kitchen");
        }

        var requestedLines = status.Menu
            .Where(item =>
                normalized.Contains(
                    item.Name,
                    StringComparison.OrdinalIgnoreCase) ||
                normalized.Contains(
                    item.ItemId,
                    StringComparison.OrdinalIgnoreCase))
            .Select(item => new McpKitchenOrderLine(item.ItemId, 1))
            .ToArray();

        if (requestedLines.Length == 0)
        {
            return new SpecialistResult(
                false,
                "I couldn't identify the requested menu item. " +
                "Please specify an item from the available menu.",
                SpecialistName: "Kitchen");
        }

        var response = await _kitchenClient.PlaceKitchenOrderAsync(
            new KitchenOrderToolRequest(
                new McpToolContext(context.GuestId, context.Room),
                requestedLines),
            cancellationToken);

        if (!response.Success)
        {
            return new SpecialistResult(
                false,
                response.Error ?? "The kitchen order could not be accepted.",
                SpecialistName: "Kitchen");
        }

        var orderedItems = response.Lines
            .Select(line => $"{line.Quantity} x {line.ItemName}")
            .ToArray();

        var allergenWarnings = response.Lines
            .Where(line => line.Allergens.Count > 0)
            .Select(line =>
                $"{line.ItemName}: {string.Join(", ", line.Allergens)}")
            .ToArray();

        var message =
            $"Order request for room {context.Room}: " +
            $"{string.Join(", ", orderedItems)}. " +
            $"Total: {response.Total:C}.";

        if (allergenWarnings.Length > 0)
        {
            message +=
                $" Allergen information: " +
                $"{string.Join("; ", allergenWarnings)}.";
        }

        if (!response.RequiresApproval ||
            !_approvalService.RequiresApproval(ApprovalAction.PlaceKitchenOrder))
        {
            var executionMessage = await _approvalService.ExecuteImmediatelyAsync(
                sessionId,
                context,
                ApprovalAction.PlaceKitchenOrder,
                $"Kitchen order for room {context.Room}: " +
                $"{string.Join(", ", orderedItems)}. Total: {response.Total:C}.",
                JsonSerializer.Serialize(requestedLines),
                cancellationToken);

            return new SpecialistResult(
                true,
                executionMessage,
                SpecialistName: "Kitchen");
        }

        var approval = await _approvalService.CreatePendingAsync(
            sessionId,
            context,
            ApprovalAction.PlaceKitchenOrder,
            $"Kitchen order for room {context.Room}: " +
            $"{string.Join(", ", orderedItems)}. Total: {response.Total:C}.",
            JsonSerializer.Serialize(requestedLines),
            cancellationToken);

        message +=
            $" This order is awaiting your approval. " +
            $"Approval ID: {approval.ApprovalId}. " +
            "It has not been placed yet.";

        return new SpecialistResult(
            true,
            message,
            RequiresApproval: true,
            ApprovalId: approval.ApprovalId,
            SpecialistName: "Kitchen");
    }

    private static SpecialistResult CreateStatusResult(
        KitchenStatusToolResponse status)
    {
        var openMessage = status.IsOpen
            ? $"The kitchen is open for {status.OpenMeal}."
            : "The kitchen is currently closed.";

        var menu = status.Menu.Select(item =>
        {
            var stock = item.Stock == 0
                ? "out of stock"
                : $"{item.Stock} available";

            var allergens = item.Allergens.Count == 0
                ? "no listed allergens"
                : $"allergens: {string.Join(", ", item.Allergens)}";

            return $"{item.Name} ({item.Price:C}, {stock}, {allergens})";
        });

        return new SpecialistResult(
            true,
            $"{openMessage} Current time: {status.CurrentTime}. " +
            $"Menu: {string.Join("; ", menu)}",
            SpecialistName: "Kitchen");
    }

    private static bool IsOrderRequest(string instruction)
    {
        var isExplicitlyReadOnly = ContainsAny(
            instruction,
            "do not place an order",
            "don't place an order",
            "dont place an order",
            "status only",
            "read-only");

        return !isExplicitlyReadOnly &&
               ContainsAny(
                   instruction,
                   "order",
                   "place",
                   "get me",
                   "bring me");
    }

    private static bool ContainsAny(
        string value,
        params string[] terms)
    {
        return terms.Any(term =>
            value.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
