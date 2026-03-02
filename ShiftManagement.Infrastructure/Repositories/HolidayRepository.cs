using Microsoft.EntityFrameworkCore;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Infrastructure.Repositories;

public class HolidayRepository : Repository<Holiday>, IHolidayRepository
{
    public HolidayRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Holiday>> GetHolidaysInRangeAsync(DateTime start, DateTime end, CancellationToken ct = default)
    {
        return await _dbSet
            .Where(h => h.Date >= start.Date && h.Date <= end.Date)
            .ToListAsync(ct);
    }

    public async Task<bool> IsHolidayAsync(DateTime date, CancellationToken ct = default)
    {
        return await _dbSet.AnyAsync(h => h.Date.Date == date.Date, ct);
    }
}
