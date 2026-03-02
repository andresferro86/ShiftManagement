using Microsoft.EntityFrameworkCore;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Infrastructure.Repositories;

public class ShiftChangeRequestRepository : IShiftChangeRequestRepository
{
    private readonly ApplicationDbContext _context;

    public ShiftChangeRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ShiftChangeRequest> AddAsync(ShiftChangeRequest entity, CancellationToken ct = default)
    {
        _context.ShiftChangeRequests.Add(entity);
        await _context.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<ShiftChangeRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.ShiftChangeRequests
            .Include(x => x.Shift).ThenInclude(s => s!.Employee).ThenInclude(e => e!.Cargo)
            .Include(x => x.RequestedByEmployee)
            .Include(x => x.RequestedToEmployee)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<ShiftChangeRequest>> GetPendingForEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        return await _context.ShiftChangeRequests
            .Include(x => x.Shift).ThenInclude(s => s!.Employee).ThenInclude(e => e!.Cargo)
            .Include(x => x.RequestedByEmployee)
            .Include(x => x.RequestedToEmployee)
            .Where(x => x.RequestedToEmployeeId == employeeId && x.Status == ChangeRequestStatus.Pending)
            .OrderByDescending(x => x.RequestedAt)
            .ToListAsync(ct);
    }

    public async Task<ShiftChangeRequest?> GetPendingByShiftIdAsync(Guid shiftId, CancellationToken ct = default)
    {
        return await _context.ShiftChangeRequests
            .Include(x => x.Shift).ThenInclude(s => s!.Employee).ThenInclude(e => e!.Cargo)
            .Include(x => x.RequestedByEmployee)
            .Include(x => x.RequestedToEmployee)
            .FirstOrDefaultAsync(x => x.ShiftId == shiftId && x.Status == ChangeRequestStatus.Pending, ct);
    }

    public async Task UpdateAsync(ShiftChangeRequest entity, CancellationToken ct = default)
    {
        _context.ShiftChangeRequests.Update(entity);
        await _context.SaveChangesAsync(ct);
    }
}
