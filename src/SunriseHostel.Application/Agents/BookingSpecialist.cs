
using System.Text.Json;
using System.Text.RegularExpressions;
using SunriseHostel.Application.Approvals;
using SunriseHostel.Application.Mcp;
using SunriseHostel.Domain.Approval;
using SunriseHostel.Domain.Context;

namespace SunriseHostel.Application.Agents;

public sealed class BookingSpecialist
{
    private readonly IBookingMcpClient _bookingClient;
    private readonly ApprovalService _approvalService;

    public BookingSpecialist(
        IBookingMcpClient bookingClient,
        ApprovalService approvalService)
    {
        _bookingClient = bookingClient;
        _approvalService = approvalService;
    }

    public async Task<SpecialistResult> HandleAsync(
        GuestContext context,
        string sessionId,
        string instruction,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instruction))
        {
            return new SpecialistResult(
                false,
                "Please specify what you need help with regarding your booking.",
                SpecialistName: "Booking");
        }

        var normalized = instruction.Trim();

        // Do not infer an action from booking data such as "checkout is ...".
        // The booking response is commonly included in the orchestrator's
        // history, and treating that field name as a guest command can create
        // an approval during a read-only status lookup.
        if (IsExplicitActionRequest(normalized, checkOut: true))
        {
            return await RequestActionAsync(
                context,
                sessionId,
                McpBookingAction.CheckOut,
                cancellationToken);
        }

        if (IsExplicitActionRequest(normalized, checkOut: false))
        {
            return await RequestActionAsync(
                context,
                sessionId,
                McpBookingAction.CheckIn,
                cancellationToken);
        }

        var response = await _bookingClient.GetBookingAsync(
            new McpToolContext(context.GuestId, context.Room),
            cancellationToken);

        if (!response.Success || response.Booking is null)
        {
            return new SpecialistResult(
                false,
                response.Error ?? "No booking was found.",
                SpecialistName: "Booking");
        }

        var booking = response.Booking;

        var message =
            $"Your booking is in room {booking.Room}. " +
            $"Check-in is {booking.CheckInDate:yyyy-MM-dd}, " +
            $"checkout is {booking.CheckOutDate:yyyy-MM-dd}, " +
            $"and your status is {booking.Status}.";

        return new SpecialistResult(
            true,
            message,
            SpecialistName: "Booking");
    }

    private async Task<SpecialistResult> RequestActionAsync(
        GuestContext context,
        string sessionId,
        McpBookingAction action,
        CancellationToken cancellationToken)
    {
        var response = await _bookingClient.RequestBookingActionAsync(
            new BookingActionToolRequest(
                new McpToolContext(context.GuestId, context.Room),
                action),
            cancellationToken);

        if (!response.Success)
        {
            return new SpecialistResult(
                false,
                response.Error ?? "The booking action could not be validated.",
                SpecialistName: "Booking");
        }

        var approvalAction = action == McpBookingAction.CheckOut
            ? ApprovalAction.CheckOut
            : ApprovalAction.CheckIn;

        var actionName = action == McpBookingAction.CheckOut
            ? "checkout"
            : "check-in";

        if (!response.RequiresApproval ||
            !_approvalService.RequiresApproval(approvalAction))
        {
            var executionMessage = await _approvalService.ExecuteImmediatelyAsync(
                sessionId,
                context,
                approvalAction,
                $"Guest requested {actionName} for room {context.Room}.",
                JsonSerializer.Serialize(new { Action = action.ToString() }),
                cancellationToken);

            return new SpecialistResult(
                true,
                executionMessage,
                SpecialistName: "Booking");
        }

        var approval = await _approvalService.CreatePendingAsync(
            sessionId,
            context,
            approvalAction,
            $"Guest requested {actionName} for room {context.Room}.",
            JsonSerializer.Serialize(new
            {
                Action = action.ToString()
            }),
            cancellationToken);

        return new SpecialistResult(
            true,
            $"Your {actionName} request for room {context.Room} " +
            $"is awaiting your approval. Approval ID: {approval.ApprovalId}. " +
            "No action has been completed yet.",
            RequiresApproval: true,
            ApprovalId: approval.ApprovalId,
            SpecialistName: "Booking");
    }

    private static bool ContainsAny(
        string value,
        params string[] terms)
    {
        return terms.Any(term =>
            value.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsExplicitActionRequest(string instruction, bool checkOut)
    {
        var actionTerms = checkOut
            ? new[] { "check out", "check-out", "checkout" }
            : new[] { "check in", "check-in", "checkin" };

        // Action words in a read-only response (for example, "checkout is
        // 2026-01-05") are not commands. Require command-like wording and
        // explicitly exclude the common booking-date/status forms.
        if (ContainsAny(instruction,
                checkOut ? "checkout is" : "check-in is",
                checkOut ? "check-out is" : "check in is",
                checkOut ? "checkout date" : "check-in date",
                checkOut ? "check-out date" : "check in date"))
        {
            return false;
        }

        return actionTerms.Any(term =>
                   instruction.StartsWith(term, StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"want to {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"would like to {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"need to {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"please {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"help me {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"can I {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"may I {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"request {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"initiate {term}", StringComparison.OrdinalIgnoreCase) ||
                   instruction.Contains($"start {term}", StringComparison.OrdinalIgnoreCase)) ||
               (checkOut && Regex.IsMatch(
                   instruction,
                   @"\b(?:please\s+)?check\s+me\s+out\b",
                   RegexOptions.IgnoreCase));
    }
}
