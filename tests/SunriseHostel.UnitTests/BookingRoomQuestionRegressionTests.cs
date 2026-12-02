using System.Reflection;
using SunriseHostel.Application.Agents;

namespace SunriseHostel.UnitTests;

public sealed class BookingRoomQuestionRegressionTests
{
    [Fact]
    public void Asking_which_assigned_room_does_not_count_as_another_room()
    {
        var method = typeof(ConciergeOrchestrator).GetMethod(
            "MentionsAnotherRoom",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);
        var result = (bool)method.Invoke(
            null,
            ["When is my checkout, and which room am I in?", "305"])!;

        Assert.False(result);
    }
}
