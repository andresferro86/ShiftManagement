using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Interfaces;

public interface IHolidayRepository : IRepository<Holiday>
{
    Task<IReadOnlyList<Holiday>> GetHolidaysInRangeAsync(DateTime start, DateTime end, CancellationToken ct = default);
    Task<bool> IsHolidayAsync(DateTime date, CancellationToken ct = default);
}
