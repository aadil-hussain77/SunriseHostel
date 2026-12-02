namespace SunriseHostel.Domain.Models;

public class Order
{
    public required string OrderId { get; init; }

    public required string GuestId { get; init; }

    public required string Room { get; init; }

    public required IReadOnlyList<OrderLine> Lines { get; init; }

    public required decimal Total { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required OrderStatus Status { get; set; }
}

public class OrderLine
{
    public required string ItemId { get; init; }

    public required string ItemName { get; init; }

    public required int Quantity { get; init; }

    public required decimal UnitPrice { get; init; }

    public decimal LineTotal => Quantity * UnitPrice;
}

public enum OrderStatus
{
    PendingApproval,
    Confirmed,
    Rejected
}