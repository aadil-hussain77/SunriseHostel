using System.Text.Json;
using System.Collections.Concurrent;
using SunriseHostel.Domain.Models;

namespace SunriseHostel.Infrastructure.Repositories;

public sealed class MenuRepository : IMenuRepository
{
    private readonly string _filePath;
    private readonly ConcurrentDictionary<string, int> _stockOverrides = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public MenuRepository(string? dataDirectory = null)
    {
        var directory = dataDirectory
            ?? Path.Combine(AppContext.BaseDirectory, "Data");

        _filePath = Path.Combine(directory, "menu.json");
    }

    public async Task<IReadOnlyList<MenuItem>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(_filePath);

        var items = await JsonSerializer.DeserializeAsync<List<MenuItem>>(
            stream,
            _jsonOptions,
            cancellationToken);

        if (items is null)
        {
            return [];
        }

        foreach (var item in items)
        {
            if (_stockOverrides.TryGetValue(item.ItemId, out var stock))
            {
                item.Stock = stock;
            }
        }

        return items;
    }

    public async Task<MenuItem?> GetByIdAsync(
        string itemId,
        CancellationToken cancellationToken = default)
    {
        var items = await GetAllAsync(cancellationToken);

        return items.FirstOrDefault(item =>
            string.Equals(item.ItemId, itemId, StringComparison.OrdinalIgnoreCase));
    }

    public Task UpdateStockAsync(
        string itemId,
        int stock,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _stockOverrides[itemId] = stock;
        return Task.CompletedTask;
    }
}