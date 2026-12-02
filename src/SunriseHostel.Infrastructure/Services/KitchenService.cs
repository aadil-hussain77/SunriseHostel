using SunriseHostel.Domain.Context;
using SunriseHostel.Domain.Models;
using SunriseHostel.Infrastructure.Repositories;

namespace SunriseHostel.Infrastructure.Services;

public sealed class KitchenService
{
    private readonly IMenuRepository _menuRepository;
    private readonly IKitchenHoursRepository _hoursRepository;
    private readonly TimeProvider _timeProvider;

    public KitchenService(
        IMenuRepository menuRepository,
        IKitchenHoursRepository hoursRepository,
        TimeProvider? timeProvider = null)
    {
        _menuRepository = menuRepository;
        _hoursRepository = hoursRepository;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<KitchenStatusResult> GetStatusAsync(
        CancellationToken cancellationToken = default)
    {
        var menu = await _menuRepository.GetAllAsync(cancellationToken);
        var hours = await _hoursRepository.GetAllAsync(cancellationToken);
        var currentTime = TimeOnly.FromDateTime(
            _timeProvider.GetLocalNow().DateTime);

        var openPeriod = hours.FirstOrDefault(period =>
            currentTime >= period.OpensAt &&
            currentTime <= period.ClosesAt);

        return new KitchenStatusResult(
            IsOpen: openPeriod is not null,
            CurrentTime: currentTime,
            OpenMeal: openPeriod?.Meal,
            Menu: menu);
    }

    public async Task<KitchenOrderValidationResult> ValidateOrderAsync(
        GuestContext context,
        IReadOnlyList<KitchenOrderLineRequest> requestedLines,
        CancellationToken cancellationToken = default)
    {
        if (requestedLines.Count == 0)
        {
            return KitchenOrderValidationResult.Failure(
                "Please specify at least one menu item.");
        }

        var status = await GetStatusAsync(cancellationToken);

        if (!status.IsOpen)
        {
            return KitchenOrderValidationResult.Failure(
                "The kitchen is currently closed and cannot accept orders.");
        }

        var lines = new List<KitchenOrderLine>();

        foreach (var requestedLine in requestedLines)
        {
            if (requestedLine.Quantity <= 0)
            {
                return KitchenOrderValidationResult.Failure(
                    $"Quantity for '{requestedLine.ItemId}' must be greater than zero.");
            }

            var menuItem = status.Menu.FirstOrDefault(item =>
                string.Equals(
                    item.ItemId,
                    requestedLine.ItemId,
                    StringComparison.OrdinalIgnoreCase));

            if (menuItem is null)
            {
                return KitchenOrderValidationResult.Failure(
                    $"Menu item '{requestedLine.ItemId}' was not found.");
            }

            if (menuItem.Stock < requestedLine.Quantity)
            {
                return KitchenOrderValidationResult.Failure(
                    $"'{menuItem.Name}' is out of stock or does not have enough stock.");
            }

            lines.Add(new KitchenOrderLine(
                menuItem.ItemId,
                menuItem.Name,
                requestedLine.Quantity,
                menuItem.Price,
                menuItem.Allergens));
        }

        var total = lines.Sum(line => line.Quantity * line.UnitPrice);

        return KitchenOrderValidationResult.RequiresApproval(
            context,
            lines,
            total,
            status.OpenMeal!);
    }
}

public sealed record KitchenOrderLineRequest(
    string ItemId,
    int Quantity);

public sealed record KitchenOrderLine(
    string ItemId,
    string ItemName,
    int Quantity,
    decimal UnitPrice,
    IReadOnlyList<string> Allergens);

public sealed record KitchenStatusResult(
    bool IsOpen,
    TimeOnly CurrentTime,
    string? OpenMeal,
    IReadOnlyList<MenuItem> Menu);

public sealed record KitchenOrderValidationResult(
    bool IsSuccess,
    bool IsRequiresApproval,
    GuestContext? Context,
    IReadOnlyList<KitchenOrderLine> Lines,
    decimal Total,
    string? Meal,
    string? Error)
{
    public static KitchenOrderValidationResult RequiresApproval(
        GuestContext context,
        IReadOnlyList<KitchenOrderLine> lines,
        decimal total,
        string meal) =>
        new(
            true,
            true,
            context,
            lines,
            total,
            meal,
            null);

    public static KitchenOrderValidationResult Failure(string error) =>
        new(
            false,
            false,
            null,
            [],
            0,
            null,
            error);
}