using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Interfaces;

public interface IShiftChangeRequestRepository
{
    Task<ShiftChangeRequest> AddAsync(ShiftChangeRequest entity, CancellationToken ct = default);
    Task<ShiftChangeRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ShiftChangeRequest>> GetPendingForEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<ShiftChangeRequest?> GetPendingByShiftIdAsync(Guid shiftId, CancellationToken ct = default);
    Task UpdateAsync(ShiftChangeRequest entity, CancellationToken ct = default);
}
