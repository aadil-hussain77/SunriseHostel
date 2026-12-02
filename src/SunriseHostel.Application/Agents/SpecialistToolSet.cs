using System.ComponentModel;
using Microsoft.Extensions.AI;
using SunriseHostel.Domain.Context;
using SunriseHostel.Application.Policies;

namespace SunriseHostel.Application.Agents;

public sealed class SpecialistToolSet
{
    private readonly BookingSpecialist _bookingSpecialist;
    private readonly KitchenSpecialist _kitchenSpecialist;

    public SpecialistToolSet(
        BookingSpecialist bookingSpecialist,
        KitchenSpecialist kitchenSpecialist)
    {
        _bookingSpecialist = bookingSpecialist;
        _kitchenSpecialist = kitchenSpecialist;
    }

    public IReadOnlyList<AITool> CreateTools(
        GuestContext context,
        string sessionId,
        ExecutionBudget budget)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentNullException.ThrowIfNull(budget);

        async Task<string> CallBookingSpecialistAsync(
            [Description("The complete booking instruction from the guest.")] string instruction)
        {
            if (!budget.TryConsumeSpecialistCall() ||
                !budget.TryConsumeToolCall("booking_specialist"))
            {
                return budget.LimitMessage("booking_specialist");
            }

            budget.AddParticipant("Booking");

            var result = await _bookingSpecialist.HandleAsync(
                context,
                sessionId,
                instruction);

            return result.Message;
        }

        async Task<string> CallKitchenSpecialistAsync(
            [Description("The complete kitchen instruction from the guest.")] string instruction)
        {
            if (!budget.TryConsumeSpecialistCall() ||
                !budget.TryConsumeToolCall("kitchen_specialist"))
            {
                return budget.LimitMessage("kitchen_specialist");
            }

            budget.AddParticipant("Kitchen");

            var result = await _kitchenSpecialist.HandleAsync(
                context,
                sessionId,
                instruction);

            return result.Message;
        }

        return
        [
            AIFunctionFactory.Create(
                CallBookingSpecialistAsync,
                name: "booking_specialist",
                description: "Delegate a complete booking request to the Booking Specialist."),
            AIFunctionFactory.Create(
                CallKitchenSpecialistAsync,
                name: "kitchen_specialist",
                description: "Delegate a complete kitchen request to the Kitchen Specialist.")
        ];
    }
}
