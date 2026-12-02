namespace SunriseHostel.Application.Mcp;

public static class McpToolNames
{
    public const string GetBooking = "booking_get";

    public const string RequestBookingAction = "booking_request_action";

    public const string GetKitchenStatus = "kitchen_get_status";

    public const string PlaceKitchenOrder = "kitchen_place_order";

    public static readonly IReadOnlySet<string> BookingTools =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            GetBooking,
            RequestBookingAction
        };

    public static readonly IReadOnlySet<string> KitchenTools =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            GetKitchenStatus,
            PlaceKitchenOrder
        };
}