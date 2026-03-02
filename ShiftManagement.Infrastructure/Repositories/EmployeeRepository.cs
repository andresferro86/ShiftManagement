using Microsoft.EntityFrameworkCore;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Infrastructure.Repositories;

public class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Employee?> GetByIdWithRoleAsync(Guid id, CancellationToken ct = default)
    {
        return await _dbSet
            .Include(e => e.Cargo)
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<Employee?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        return await _dbSet.Include(e => e.Cargo).FirstOrDefaultAsync(e => e.Email == email, ct);
    }

    public override async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken ct = default)
    {
        return await _dbSet.Include(e => e.Cargo).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Employee>> GetActiveEmployeesAsync(CancellationToken ct = default)
    {
        return await _dbSet
            .Include(e => e.Cargo)
            .Where(e => e.Activo)
            .ToListAsync(ct);
    }

    public async Task UpdateSignatureAsync(Guid employeeId, byte[]? signatureImage, CancellationToken ct = default)
    {
        var emp = await _dbSet.FirstOrDefaultAsync(e => e.Id == employeeId, ct);
        if (emp != null)
        {
            emp.SignatureImage = signatureImage;
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task<byte[]?> GetSignatureAsync(Guid employeeId, CancellationToken ct = default)
    {
        return await _dbSet
            .Where(e => e.Id == employeeId)
            .Select(e => e.SignatureImage)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> HasSignatureAsync(Guid employeeId, CancellationToken ct = default)
    {
        return await _dbSet
            .Where(e => e.Id == employeeId && e.SignatureImage != null)
            .AnyAsync(ct);
    }
}
