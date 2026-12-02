namespace SunriseHostel.Domain.Models;

public class KitchenHours
{
    public required string Meal { get; init; }

    public required TimeOnly OpensAt { get; init; }

    public required TimeOnly ClosesAt { get; init; }
}