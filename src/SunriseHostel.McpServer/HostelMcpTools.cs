
using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using SunriseHostel.Application.Mcp;
using SunriseHostel.Domain.Context;
using SunriseHostel.Infrastructure.Services;

namespace SunriseHostel.McpServer;

[McpServerToolType]
public sealed class HostelMcpTools
{
    private readonly BookingService _bookingService;
    private readonly KitchenService _kitchenService;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public HostelMcpTools(
        BookingService bookingService,
        KitchenService kitchenService)
    {
        _bookingService = bookingService;
        _kitchenService = kitchenService;
    }

    [McpServerTool(Name = McpToolNames.GetBooking)]
    [Description("Returns the guest's booking, room, dates, and status.")]
    public async Task<string> GetBookingAsync(
        string guestId,
        string room,
        CancellationToken cancellationToken = default)
    {
        var context = new GuestContext(guestId, room);

        var result = await _bookingService.GetBookingAsync(
            context,
            cancellationToken);

        return JsonSerializer.Serialize(new
        {
            Success = result.IsSuccess,
            result.Booking,
            result.Error
        });
    }

    [McpServerTool(Name = McpToolNames.RequestBookingAction)]
    [Description("Validates a check-in or checkout request and returns an approval proposal.")]
    public async Task<string> RequestBookingActionAsync(
        string guestId,
        string room,
        string action,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<BookingAction>(
                action,
                true,
                out var parsedAction))
        {
            return JsonSerializer.Serialize(new
            {
                Success = false,
                RequiresApproval = false,
                Booking = (object?)null,
                Action = action,
                Error = $"Unsupported booking action '{action}'."
            });
        }

        var context = new GuestContext(guestId, room);

        var result = await _bookingService.ValidateActionAsync(
            context,
            parsedAction,
            cancellationToken);

        return JsonSerializer.Serialize(new
        {
            Success = result.IsSuccess,
            RequiresApproval = result.IsRequiresApproval,
            result.Booking,
            Action = action,
            result.Error
        });
    }

    [McpServerTool(Name = McpToolNames.GetKitchenStatus)]
    [Description("Returns kitchen opening status, menu items, prices, allergens, and stock.")]
    public async Task<string> GetKitchenStatusAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await _kitchenService.GetStatusAsync(
            cancellationToken);

        return JsonSerializer.Serialize(new
        {
            result.IsOpen,
            CurrentTime = result.CurrentTime.ToString("HH:mm"),
            result.OpenMeal,
            result.Menu
        });
    }

    [McpServerTool(Name = McpToolNames.PlaceKitchenOrder)]
    [Description("Validates a multi-item kitchen order and returns an approval proposal.")]
    public async Task<string> PlaceKitchenOrderAsync(
        string guestId,
        string room,

        [Description("JSON array containing itemId and quantity for each order line.")]
        string linesJson,

        CancellationToken cancellationToken = default)
    {
        var requestedLines =
            JsonSerializer.Deserialize<List<KitchenOrderLineRequest>>(
                linesJson,
                JsonOptions);

        if (requestedLines is null || requestedLines.Count == 0)
        {
            return JsonSerializer.Serialize(new
            {
                Success = false,
                RequiresApproval = false,
                Lines = Array.Empty<object>(),
                Total = 0m,
                Meal = (string?)null,
                Error = "At least one order item is required."
            });
        }

        var context = new GuestContext(guestId, room);

        var result = await _kitchenService.ValidateOrderAsync(
            context,
            requestedLines,
            cancellationToken);

        return JsonSerializer.Serialize(new
        {
            Success = result.IsSuccess,
            RequiresApproval = result.IsRequiresApproval,
            Lines = result.Lines.Select(line => new
            {
                line.ItemId,
                line.ItemName,
                line.Quantity,
                line.UnitPrice,
                line.Allergens
            }),
            result.Total,
            result.Meal,
            result.Error
        });
    }
}
