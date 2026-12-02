
using System.Text.Json;
using SunriseHostel.Application.Mcp;

namespace SunriseHostel.Infrastructure.Mcp;

public sealed class KitchenMcpClient : IKitchenMcpClient
{
    private readonly McpConnectionManager _connectionManager;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public KitchenMcpClient(McpConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public IReadOnlySet<string> AllowedTools =>
        McpToolNames.KitchenTools;

    public async Task<KitchenStatusToolResponse> GetKitchenStatusAsync(
        CancellationToken cancellationToken = default)
    {
        EnsureAllowed(McpToolNames.GetKitchenStatus);

        var json = await _connectionManager.CallToolAsync(
            McpToolNames.GetKitchenStatus,
            new Dictionary<string, object?>(),
            cancellationToken);

        return DeserializeResponse<KitchenStatusToolResponse>(json);
    }

    public async Task<KitchenOrderToolResponse> PlaceKitchenOrderAsync(
        KitchenOrderToolRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureAllowed(McpToolNames.PlaceKitchenOrder);

        var linesJson = JsonSerializer.Serialize(
            request.Lines.Select(line => new
            {
                itemId = line.ItemId,
                quantity = line.Quantity
            }));

        var arguments = new Dictionary<string, object?>
        {
            ["guestId"] = request.Context.GuestId,
            ["room"] = request.Context.Room,
            ["linesJson"] = linesJson
        };

        var json = await _connectionManager.CallToolAsync(
            McpToolNames.PlaceKitchenOrder,
            arguments,
            cancellationToken);

        return DeserializeResponse<KitchenOrderToolResponse>(json);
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
                $"Kitchen specialist is not allowed to use '{toolName}'.");
        }
    }
}
