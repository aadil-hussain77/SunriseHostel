namespace SunriseHostel.Domain.Models;

public class Booking
{
    public required string BookingId { get; init; }

    public required string GuestId { get; init; }

    public required string Room { get; init; }

    public required DateOnly CheckInDate { get; init; }

    public required DateOnly CheckOutDate { get; init; }

    public required BookingStatus Status { get; init; }
}

public enum BookingStatus
{
    Booked,
    CheckedIn,
    CheckedOut
}