using SunriseHostel.Domain.Context;
using SunriseHostel.Domain.Models;

namespace SunriseHostel.Application.Mcp;

public sealed record McpToolContext(
    string GuestId,
    string Room)
{
    public GuestContext ToDomainContext() =>
        new(GuestId, Room);
}

public sealed record BookingActionToolRequest(
    McpToolContext Context,
    McpBookingAction Action);

public sealed record KitchenOrderToolRequest(
    McpToolContext Context,
    IReadOnlyList<McpKitchenOrderLine> Lines);

public sealed record McpKitchenOrderLine(
    string ItemId,
    int Quantity);

public sealed record BookingToolResponse(
    bool Success,
    Booking? Booking,
    string? Error);

public sealed record BookingActionToolResponse(
    bool Success,
    bool RequiresApproval,
    Booking? Booking,
    McpBookingAction? Action,
    string? Error);

public sealed record KitchenStatusToolResponse(
    bool IsOpen,
    string CurrentTime,
    string? OpenMeal,
    IReadOnlyList<MenuItem> Menu);

public sealed record KitchenOrderToolResponse(
    bool Success,
    bool RequiresApproval,
    IReadOnlyList<McpKitchenOrderLineResult> Lines,
    decimal Total,
    string? Meal,
    string? Error);

public sealed record McpKitchenOrderLineResult(
    string ItemId,
    string ItemName,
    int Quantity,
    decimal UnitPrice,
    IReadOnlyList<string> Allergens);

public enum McpBookingAction
{
    CheckIn,
    CheckOut
}