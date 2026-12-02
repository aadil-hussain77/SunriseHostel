using SunriseHostel.Domain.Models;

namespace SunriseHostel.Infrastructure.Repositories;

public interface IKitchenHoursRepository
{
    Task<IReadOnlyList<KitchenHours>> GetAllAsync(
        CancellationToken cancellationToken = default);
}