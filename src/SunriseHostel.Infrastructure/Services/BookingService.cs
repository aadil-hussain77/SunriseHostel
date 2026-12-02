using SunriseHostel.Domain.Context;
using SunriseHostel.Domain.Models;
using SunriseHostel.Infrastructure.Repositories;

namespace SunriseHostel.Infrastructure.Services;

public sealed class BookingService
{
    private readonly IBookingRepository _bookingRepository;

    public BookingService(IBookingRepository bookingRepository)
    {
        _bookingRepository = bookingRepository;
    }

    public async Task<BookingResult> GetBookingAsync(
        GuestContext context,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetForGuestAsync(
            context,
            cancellationToken);

        if (booking is null)
        {
            return BookingResult.Failure(
                "No booking was found for the logged-in guest and room.");
        }

        return BookingResult.Success(booking);
    }

    public async Task<BookingActionResult> ValidateActionAsync(
        GuestContext context,
        BookingAction action,
        CancellationToken cancellationToken = default)
    {
        var booking = await _bookingRepository.GetForGuestAsync(
            context,
            cancellationToken);

        if (booking is null)
        {
            return BookingActionResult.Failure(
                "No booking was found for the logged-in guest and room.");
        }

        var validationMessage = action switch
        {
            BookingAction.CheckIn when booking.Status != BookingStatus.Booked =>
                "Check-in is only available for a booking that has not been checked in yet.",

            BookingAction.CheckOut when booking.Status != BookingStatus.CheckedIn =>
                "Checkout is only available for a guest who is currently checked in.",

            _ => null
        };

        if (validationMessage is not null)
        {
            return BookingActionResult.Failure(validationMessage);
        }

        return BookingActionResult.RequiresApproval(booking, action);
    }
}

public enum BookingAction
{
    CheckIn,
    CheckOut
}

public sealed record BookingResult(
    bool IsSuccess,
    Booking? Booking,
    string? Error)
{
    public static BookingResult Success(Booking booking) =>
        new(true, booking, null);

    public static BookingResult Failure(string error) =>
        new(false, null, error);
}

public sealed record BookingActionResult(
    bool IsSuccess,
    bool IsRequiresApproval,
    Booking? Booking,
    BookingAction? Action,
    string? Error)
{
    public static BookingActionResult RequiresApproval(
        Booking booking,
        BookingAction action) =>
        new(true, true, booking, action, null);

    public static BookingActionResult Failure(string error) =>
        new(false, false, null, null, error);
}