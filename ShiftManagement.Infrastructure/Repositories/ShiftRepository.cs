using Microsoft.EntityFrameworkCore;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Infrastructure.Repositories;

public class ShiftRepository : Repository<Shift>, IShiftRepository
{
    public ShiftRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Shift?> GetByIdWithEmployeeAsync(Guid id, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(s => s.Employee).ThenInclude(e => e!.Cargo)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<IReadOnlyList<Shift>> GetByEmployeeAndDateRangeAsync(Guid employeeId, DateTime start, DateTime end, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(s => s.Employee).ThenInclude(e => e.Cargo)
            .Where(s => s.EmployeeId == employeeId && s.StartDateTime < end && s.EndDateTime > start)
            .OrderBy(s => s.StartDateTime)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Shift>> GetByDateRangeAsync(DateTime start, DateTime end, Guid? employeeId = null, CancellationToken ct = default)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(s => s.Employee).ThenInclude(e => e.Cargo)
            .Where(s => s.StartDateTime < end && s.EndDateTime > start);

        if (employeeId.HasValue)
            query = query.Where(s => s.EmployeeId == employeeId.Value);

        return await query.OrderBy(s => s.StartDateTime).ToListAsync(ct);
    }

    public async Task<bool> HasOverlappingShiftAsync(Guid employeeId, DateTime start, DateTime end, Guid? excludeShiftId = null, CancellationToken ct = default)
    {
        var query = _dbSet.Where(s => s.EmployeeId == employeeId &&
            s.StartDateTime < end && s.EndDateTime > start);

        if (excludeShiftId.HasValue)
            query = query.Where(s => s.Id != excludeShiftId.Value);

        return await query.AnyAsync(ct);
    }

    public async Task<int> GetPendingConfirmationCountAsync(DateTime? start = null, DateTime? end = null, Guid? employeeId = null, CancellationToken ct = default)
    {
        var query = _dbSet.Where(s => s.Status == ShiftStatus.PendingConfirmation);
        if (start.HasValue) query = query.Where(s => s.StartDateTime >= start.Value);
        if (end.HasValue) query = query.Where(s => s.EndDateTime <= end.Value);
        if (employeeId.HasValue) query = query.Where(s => s.EmployeeId == employeeId.Value);
        return await query.CountAsync(ct);
    }

    public async Task<int> GetConfirmedCountAsync(DateTime? start = null, DateTime? end = null, Guid? employeeId = null, CancellationToken ct = default)
    {
        var query = _dbSet.Where(s => s.Status == ShiftStatus.Confirmed);
        if (start.HasValue) query = query.Where(s => s.StartDateTime >= start.Value);
        if (end.HasValue) query = query.Where(s => s.EndDateTime <= end.Value);
        if (employeeId.HasValue) query = query.Where(s => s.EmployeeId == employeeId.Value);
        return await query.CountAsync(ct);
    }
}
