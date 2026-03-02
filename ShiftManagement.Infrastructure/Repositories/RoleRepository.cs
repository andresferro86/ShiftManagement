using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Infrastructure.Repositories;

public class RoleRepository : Repository<Role>, IRoleRepository
{
    public RoleRepository(ApplicationDbContext context) : base(context)
    {
    }
}
