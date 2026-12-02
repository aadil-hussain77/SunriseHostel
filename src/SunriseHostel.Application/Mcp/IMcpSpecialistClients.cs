namespace SunriseHostel.Application.Mcp;

public interface IBookingMcpClient
{
    IReadOnlySet<string> AllowedTools { get; }

    Task<BookingToolResponse> GetBookingAsync(
        McpToolContext context,
        CancellationToken cancellationToken = default);

    Task<BookingActionToolResponse> RequestBookingActionAsync(
        BookingActionToolRequest request,
        CancellationToken cancellationToken = default);
}

public interface IKitchenMcpClient
{
    IReadOnlySet<string> AllowedTools { get; }

    Task<KitchenStatusToolResponse> GetKitchenStatusAsync(
        CancellationToken cancellationToken = default);

    Task<KitchenOrderToolResponse> PlaceKitchenOrderAsync(
        KitchenOrderToolRequest request,
        CancellationToken cancellationToken = default);
}