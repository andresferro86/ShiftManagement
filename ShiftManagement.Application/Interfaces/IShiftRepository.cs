using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Interfaces;

public interface IShiftRepository : IRepository<Shift>
{
    Task<Shift?> GetByIdWithEmployeeAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Shift>> GetByEmployeeAndDateRangeAsync(Guid employeeId, DateTime start, DateTime end, CancellationToken ct = default);
    Task<IReadOnlyList<Shift>> GetByDateRangeAsync(DateTime start, DateTime end, Guid? employeeId = null, CancellationToken ct = default);
    Task<bool> HasOverlappingShiftAsync(Guid employeeId, DateTime start, DateTime end, Guid? excludeShiftId = null, CancellationToken ct = default);
    Task<int> GetPendingConfirmationCountAsync(DateTime? start = null, DateTime? end = null, Guid? employeeId = null, CancellationToken ct = default);
    Task<int> GetConfirmedCountAsync(DateTime? start = null, DateTime? end = null, Guid? employeeId = null, CancellationToken ct = default);
}
