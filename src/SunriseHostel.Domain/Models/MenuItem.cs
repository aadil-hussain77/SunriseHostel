namespace SunriseHostel.Domain.Models;

public class MenuItem
{
    public required string ItemId { get; init; }

    public required string Name { get; init; }

    public required decimal Price { get; init; }

    public required IReadOnlyList<string> Allergens { get; init; }

    public required int Stock { get; set; }
}