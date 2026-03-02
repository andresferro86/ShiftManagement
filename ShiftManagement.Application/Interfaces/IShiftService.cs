using ShiftManagement.Application.DTOs;

namespace ShiftManagement.Application.Interfaces;


public interface IShiftService
{
    Task<ShiftDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ShiftDto>> GetByEmployeeAndDateRangeAsync(Guid employeeId, DateTime start, DateTime end, CancellationToken ct = default);
    Task<IReadOnlyList<ShiftDto>> GetByDateRangeAsync(DateTime start, DateTime end, Guid? employeeId = null, CancellationToken ct = default);
    Task<ShiftDto> CreateAsync(CreateShiftDto dto, CancellationToken ct = default);
    Task<ShiftDto> UpdateAsync(Guid id, UpdateShiftDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ShiftDto>> GenerateShiftsAsync(GenerateShiftsDto dto, CancellationToken ct = default);
    Task<ShiftDto> ConfirmShiftAsync(Guid shiftId, Guid employeeId, CancellationToken ct = default);
    Task<ShiftDto> RequestChangeAsync(Guid shiftId, Guid employeeId, Guid targetEmployeeId, string comment, CancellationToken ct = default);
    Task<IReadOnlyList<EligibleColleagueDto>> GetEligibleColleaguesForSwapAsync(Guid shiftId, Guid employeeId, CancellationToken ct = default);
    Task<IReadOnlyList<ShiftChangeRequestDto>> GetPendingChangeRequestsForEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<ShiftDto> ApproveChangeRequestAsync(Guid shiftId, Guid confirmingEmployeeId, CancellationToken ct = default);
    Task<ShiftDto> RejectChangeRequestAsync(Guid shiftId, Guid rejectingEmployeeId, CancellationToken ct = default);
    Task<IReadOnlyList<ShiftDto>> GetPendingConfirmationAsync(DateTime? start = null, DateTime? end = null, Guid? employeeId = null, CancellationToken ct = default);
    Task<OnDutyDto> GetCurrentlyOnDutyAsync(CancellationToken ct = default);
}
