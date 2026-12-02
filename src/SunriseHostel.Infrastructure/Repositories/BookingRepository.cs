using System.Collections.Concurrent;
using System.Text.Json;
using SunriseHostel.Domain.Context;
using SunriseHostel.Domain.Models;

namespace SunriseHostel.Infrastructure.Repositories;

public sealed class BookingRepository : IBookingRepository
{
    private readonly string _filePath;
    // Status changes are intentionally scoped to this repository instance. The source
    // JSON is the fresh-start snapshot; an approved action changes only this process.
    private readonly ConcurrentDictionary<string, BookingStatus> _statusOverrides = new(
        StringComparer.Ordinal);

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public BookingRepository(string? dataDirectory = null)
    {
        var directory = dataDirectory
            ?? Path.Combine(AppContext.BaseDirectory, "Data");

        _filePath = Path.Combine(directory, "guests-bookings.json");
    }

    public async Task<Booking?> GetForGuestAsync(
        GuestContext context,
        CancellationToken cancellationToken = default)
    {
        return await FindBookingAsync(
            context.GuestId,
            context.Room,
            cancellationToken);
    }

    public async Task<Booking?> GetByGuestAndRoomAsync(
        GuestContext context,
        string requestedRoom,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(
                context.Room,
                requestedRoom,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return await FindBookingAsync(
            context.GuestId,
            requestedRoom,
            cancellationToken);
    }

    public async Task<Booking> UpdateStatusAsync(
        GuestContext context,
        BookingStatus status,
        CancellationToken cancellationToken = default)
    {
        var booking = await FindBookingAsync(
            context.GuestId,
            context.Room,
            cancellationToken)
            ?? throw new InvalidOperationException("The booking no longer exists.");

        var updated = new Booking
        {
            BookingId = booking.BookingId,
            GuestId = booking.GuestId,
            Room = booking.Room,
            CheckInDate = booking.CheckInDate,
            CheckOutDate = booking.CheckOutDate,
            Status = status
        };

        _statusOverrides[BookingKey(context.GuestId, context.Room)] = status;
        return updated;
    }

    private async Task<Booking?> FindBookingAsync(
        string guestId,
        string room,
        CancellationToken cancellationToken)
    {
        var records = await ReadBookingRecordAsync(cancellationToken);

        var record = records?.FirstOrDefault(item =>
            string.Equals(
                item.GuestId,
                guestId,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                item.Room,
                room,
                StringComparison.OrdinalIgnoreCase));

        if (record is null)
        {
            return null;
        }

        var status = _statusOverrides.TryGetValue(
            BookingKey(guestId, room),
            out var overrideStatus)
            ? overrideStatus
            : ParseStatus(record.Status);

        return CreateBooking(record, status);
    }

    private async Task<List<BookingRecord>?> ReadBookingRecordAsync(
        CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<BookingRecord>>(
            stream,
            _jsonOptions,
            cancellationToken);
    }

    private static Booking CreateBooking(BookingRecord record, BookingStatus status) => new()
    {
        BookingId = record.BookingId ?? $"booking-{record.GuestId}",
        GuestId = record.GuestId,
        Room = record.Room,
        CheckInDate = DateOnly.Parse(record.CheckInDate),
        CheckOutDate = DateOnly.Parse(record.CheckOutDate),
        Status = status
    };

    private static string BookingKey(string guestId, string room) =>
        $"{guestId.Trim().ToUpperInvariant()}::{room.Trim().ToUpperInvariant()}";

    private static BookingStatus ParseStatus(string status)
    {
        return status.Trim().ToLowerInvariant() switch
        {
            "booked" => BookingStatus.Booked,
            "checked-in" => BookingStatus.CheckedIn,
            "checked-out" => BookingStatus.CheckedOut,
            _ => throw new InvalidDataException(
                $"Unsupported booking status '{status}'.")
        };
    }

    private sealed class BookingRecord
    {
        public string? BookingId { get; set; }

        public required string GuestId { get; set; }

        public required string Room { get; set; }

        public required string CheckInDate { get; set; }

        public required string CheckOutDate { get; set; }

        public required string Status { get; set; }
    }
}