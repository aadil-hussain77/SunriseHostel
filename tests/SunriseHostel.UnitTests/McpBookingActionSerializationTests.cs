using System.Text.Json;
using SunriseHostel.Application.Agents;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Application.Mcp;
using SunriseHostel.Domain.Approval;
using SunriseHostel.Domain.Context;
using SunriseHostel.Domain.Models;
using SunriseHostel.Infrastructure.Approvals;
using SunriseHostel.Infrastructure.Repositories;

namespace SunriseHostel.UnitTests;

public sealed class McpBookingActionSerializationTests
{
    [Fact]
    public void ServerResponseActionString_deserializes_to_typed_action()
    {
        const string json = "{\"Success\":true,\"RequiresApproval\":true,\"Booking\":null,\"Action\":\"CheckIn\",\"Error\":null}";

        var response = JsonSerializer.Deserialize<BookingActionToolResponse>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters =
                {
                    new System.Text.Json.Serialization.JsonStringEnumConverter()
                }
            });

        Assert.NotNull(response);
        Assert.Equal(McpBookingAction.CheckIn, response.Action);
    }

    [Fact]
    public async Task BookingStatus_is_fresh_from_json_and_checkout_is_process_local()
    {
        var dataDirectory = Path.Combine(
            Path.GetTempPath(),
            $"sunrise-hostel-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dataDirectory);

        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(dataDirectory, "guests-bookings.json"),
                "[{\"guestId\":\"guest-305\",\"room\":\"305\",\"checkInDate\":\"2026-11-30\",\"checkOutDate\":\"2026-12-05\",\"status\":\"checked-in\"}]");

            var context = new GuestContext("guest-305", "305");
            var repository = new BookingRepository(dataDirectory);

            var freshBooking = await repository.GetForGuestAsync(context);
            Assert.NotNull(freshBooking);
            Assert.Equal(BookingStatus.CheckedIn, freshBooking.Status);
            Assert.Equal(new DateOnly(2026, 11, 30), freshBooking.CheckInDate);
            Assert.Equal(new DateOnly(2026, 12, 5), freshBooking.CheckOutDate);

            await repository.UpdateStatusAsync(context, BookingStatus.CheckedOut);
            var currentBooking = await repository.GetForGuestAsync(context);
            Assert.NotNull(currentBooking);
            Assert.Equal(BookingStatus.CheckedOut, currentBooking.Status);

            var newApplicationRepository = new BookingRepository(dataDirectory);
            var newApplicationBooking = await newApplicationRepository.GetForGuestAsync(context);
            Assert.NotNull(newApplicationBooking);
            Assert.Equal(BookingStatus.CheckedIn, newApplicationBooking.Status);
        }
        finally
        {
            Directory.Delete(dataDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task Kitchen_specialist_returns_the_full_menu_for_a_direct_menu_request()
    {
        var client = new FakeKitchenClient();
        var approvalService = new ApprovalService(
            new InMemoryApprovalRepository(),
            new NoOpApprovalActionExecutor(),
            new ApprovalPolicy([]));
        var specialist = new KitchenSpecialist(client, approvalService);

        var result = await specialist.HandleAsync(
            new GuestContext("guest-305", "305"),
            "menu-session",
            "provide the full kitchen menu");

        Assert.True(result.Success);
        Assert.Contains("Full English Breakfast", result.Message);
        Assert.Contains("allergens: eggs", result.Message);
        Assert.Equal(1, client.StatusCalls);
    }

    private sealed class FakeKitchenClient : IKitchenMcpClient
    {
        public int StatusCalls { get; private set; }

        public IReadOnlySet<string> AllowedTools => new HashSet<string>();

        public Task<KitchenStatusToolResponse> GetKitchenStatusAsync(
            CancellationToken cancellationToken = default)
        {
            StatusCalls++;
            return Task.FromResult(new KitchenStatusToolResponse(
                true,
                "12:00",
                "Lunch",
                [new MenuItem
                {
                    ItemId = "breakfast",
                    Name = "Full English Breakfast",
                    Price = 12.50m,
                    Allergens = ["eggs"],
                    Stock = 4
                }]));
        }

        public Task<KitchenOrderToolResponse> PlaceKitchenOrderAsync(
            KitchenOrderToolRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class NoOpApprovalActionExecutor : IApprovalActionExecutor
    {
        public Task<string> ExecuteAsync(
            ApprovalRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult("not used");
    }
}
