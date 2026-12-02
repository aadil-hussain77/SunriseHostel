using SunriseHostel.Domain.Models;

namespace SunriseHostel.Infrastructure.Repositories;

public interface IMenuRepository
{
    Task<IReadOnlyList<MenuItem>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<MenuItem?> GetByIdAsync(
        string itemId,
        CancellationToken cancellationToken = default);

    Task UpdateStockAsync(
        string itemId,
        int stock,
        CancellationToken cancellationToken = default);
}