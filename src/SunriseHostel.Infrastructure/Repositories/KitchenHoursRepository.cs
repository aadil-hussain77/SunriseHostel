using System.Text.Json;
using SunriseHostel.Domain.Models;

namespace SunriseHostel.Infrastructure.Repositories;

public sealed class KitchenHoursRepository : IKitchenHoursRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public KitchenHoursRepository(string? dataDirectory = null)
    {
        var directory = dataDirectory
            ?? Path.Combine(AppContext.BaseDirectory, "Data");

        _filePath = Path.Combine(directory, "kitchen-hours.json");
    }

    public async Task<IReadOnlyList<KitchenHours>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(_filePath);

        var hours = await JsonSerializer.DeserializeAsync<List<KitchenHours>>(
            stream,
            _jsonOptions,
            cancellationToken);

        return hours ?? [];
    }
}