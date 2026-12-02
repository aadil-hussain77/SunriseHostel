using System.Text.Json;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Application.Mcp;
using SunriseHostel.Domain.Approval;
using SunriseHostel.Domain.Models;
using SunriseHostel.Infrastructure.Repositories;

namespace SunriseHostel.Infrastructure.Approvals;

public sealed class InMemoryApprovalActionExecutor : IApprovalActionExecutor
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IMenuRepository _menuRepository;

    public InMemoryApprovalActionExecutor(
        IBookingRepository bookingRepository,
        IMenuRepository menuRepository)
    {
        _bookingRepository = bookingRepository;
        _menuRepository = menuRepository;
    }

    public async Task<string> ExecuteAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return request.Action switch
        {
            ApprovalAction.CheckIn => await ExecuteBookingActionAsync(
                request,
                BookingStatus.CheckedIn,
                cancellationToken),
            ApprovalAction.CheckOut => await ExecuteBookingActionAsync(
                request,
                BookingStatus.CheckedOut,
                cancellationToken),
            ApprovalAction.PlaceKitchenOrder => await ExecuteKitchenOrderAsync(
                request,
                cancellationToken),
            _ => throw new InvalidOperationException(
                $"Unsupported approval action '{request.Action}'.")
        };
    }

    private async Task<string> ExecuteBookingActionAsync(
        ApprovalRequest request,
        BookingStatus targetStatus,
        CancellationToken cancellationToken)
    {
        var booking = await GetBookingAsync(request, cancellationToken);

        var expectedStatus = targetStatus == BookingStatus.CheckedIn
            ? BookingStatus.Booked
            : BookingStatus.CheckedIn;

        if (booking.Status != expectedStatus)
        {
            throw new InvalidOperationException(
                $"Booking is no longer eligible for {targetStatus}.");
        }

        var updated = await _bookingRepository.UpdateStatusAsync(
            new Domain.Context.GuestContext(request.GuestId, request.Room),
            targetStatus,
            cancellationToken);

        return $"Booking {updated.BookingId} for room {updated.Room} is now {targetStatus}.";
    }

    private async Task<string> ExecuteKitchenOrderAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PayloadJson))
        {
            throw new InvalidOperationException("The kitchen order payload is missing.");
        }

        var requestedLines = JsonSerializer.Deserialize<List<McpKitchenOrderLine>>(
            request.PayloadJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (requestedLines is null || requestedLines.Count == 0)
        {
            throw new InvalidOperationException("The kitchen order payload is empty.");
        }

        var menu = await _menuRepository.GetAllAsync(cancellationToken);
        var orderLines = new List<OrderLine>();

        foreach (var requestedLine in requestedLines)
        {
            var menuItem = menu.FirstOrDefault(item =>
                string.Equals(item.ItemId, requestedLine.ItemId, StringComparison.OrdinalIgnoreCase));

            if (menuItem is null)
            {
                throw new InvalidOperationException(
                    $"Menu item '{requestedLine.ItemId}' was not found.");
            }

            var available = menuItem.Stock;
            if (available < requestedLine.Quantity)
            {
                throw new InvalidOperationException(
                    $"'{menuItem.Name}' does not have enough stock.");
            }

            await _menuRepository.UpdateStockAsync(
                menuItem.ItemId,
                available - requestedLine.Quantity,
                cancellationToken);
            orderLines.Add(new OrderLine
            {
                ItemId = menuItem.ItemId,
                ItemName = menuItem.Name,
                Quantity = requestedLine.Quantity,
                UnitPrice = menuItem.Price
            });
        }

        var order = new Order
        {
            OrderId = $"order-{Guid.NewGuid():N}",
            GuestId = request.GuestId,
            Room = request.Room,
            Lines = orderLines,
            Total = orderLines.Sum(line => line.LineTotal),
            CreatedAt = DateTimeOffset.UtcNow,
            Status = OrderStatus.Confirmed
        };

        return $"Order {order.OrderId} for room {order.Room} was confirmed for {order.Total:C}.";
    }

    private async Task<Booking> GetBookingAsync(
        ApprovalRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetForGuestAsync(
            new Domain.Context.GuestContext(request.GuestId, request.Room),
            cancellationToken)
            ?? throw new InvalidOperationException("The booking no longer exists.");

        return booking;
    }
}
