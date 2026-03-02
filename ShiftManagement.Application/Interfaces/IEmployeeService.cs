using ShiftManagement.Application.DTOs;

namespace ShiftManagement.Application.Interfaces;

public interface IEmployeeService
{
    Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken ct = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct = default);
    Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task CompleteProfileAsync(Guid employeeId, CompleteProfileDto dto, CancellationToken ct = default);
}
