using ShiftManagement.Application.DTOs;

namespace ShiftManagement.Application.Interfaces;

public interface IRoleService
{
    Task<RoleDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<RoleDto>> GetAllAsync(CancellationToken ct = default);
    Task<RoleDto> CreateAsync(CreateRoleDto dto, CancellationToken ct = default);
    Task<RoleDto> UpdateAsync(Guid id, UpdateRoleDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
