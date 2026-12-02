using SunriseHostel.Domain.Context;
using SunriseHostel.Domain.Models;

namespace SunriseHostel.Infrastructure.Repositories;

public interface IBookingRepository
{
    Task<Booking?> GetForGuestAsync(
        GuestContext context,
        CancellationToken cancellationToken = default);

    Task<Booking?> GetByGuestAndRoomAsync(
        GuestContext context,
        string requestedRoom,
        CancellationToken cancellationToken = default);

    Task<Booking> UpdateStatusAsync(
        GuestContext context,
        BookingStatus status,
        CancellationToken cancellationToken = default);
}