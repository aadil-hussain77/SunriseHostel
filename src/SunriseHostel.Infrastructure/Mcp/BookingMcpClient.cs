
using System.Text.Json;
using System.Text.Json.Serialization;
using SunriseHostel.Application.Mcp;

namespace SunriseHostel.Infrastructure.Mcp;

public sealed class BookingMcpClient : IBookingMcpClient
{
    private readonly McpConnectionManager _connectionManager;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public BookingMcpClient(McpConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public IReadOnlySet<string> AllowedTools =>
        McpToolNames.BookingTools;

    public async Task<BookingToolResponse> GetBookingAsync(
        McpToolContext context,
        CancellationToken cancellationToken = default)
    {
        EnsureAllowed(McpToolNames.GetBooking);

        var arguments = new Dictionary<string, object?>
        {
            ["guestId"] = context.GuestId,
            ["room"] = context.Room
        };

        var json = await _connectionManager.CallToolAsync(
            McpToolNames.GetBooking,
            arguments,
            cancellationToken);

        return DeserializeResponse<BookingToolResponse>(json);
    }

    public async Task<BookingActionToolResponse> RequestBookingActionAsync(
        BookingActionToolRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAllowed(McpToolNames.RequestBookingAction);

        var arguments = new Dictionary<string, object?>
        {
            ["guestId"] = request.Context.GuestId,
            ["room"] = request.Context.Room,
            ["action"] = request.Action.ToString()
        };

        var json = await _connectionManager.CallToolAsync(
            McpToolNames.RequestBookingAction,
            arguments,
            cancellationToken);

        return DeserializeResponse<BookingActionToolResponse>(json);
    }

    private static T DeserializeResponse<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new InvalidOperationException(
                $"Could not deserialize MCP response to {typeof(T).Name}.");
    }

    private void EnsureAllowed(string toolName)
    {
        if (!AllowedTools.Contains(toolName))
        {
            throw new InvalidOperationException(
                $"Booking specialist is not allowed to use '{toolName}'.");
        }
    }
}
