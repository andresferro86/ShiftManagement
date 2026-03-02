using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Interfaces;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Employee?> GetByIdWithRoleAsync(Guid id, CancellationToken ct = default);
    Task<Employee?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<IReadOnlyList<Employee>> GetActiveEmployeesAsync(CancellationToken ct = default);
    Task UpdateSignatureAsync(Guid employeeId, byte[]? signatureImage, CancellationToken ct = default);
    Task<byte[]?> GetSignatureAsync(Guid employeeId, CancellationToken ct = default);
    Task<bool> HasSignatureAsync(Guid employeeId, CancellationToken ct = default);
}
