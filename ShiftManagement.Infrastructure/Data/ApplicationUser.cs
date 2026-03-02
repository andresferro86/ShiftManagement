using Microsoft.AspNetCore.Identity;

namespace ShiftManagement.Infrastructure.Data;

public class ApplicationUser : IdentityUser
{
    public string? Nombre { get; set; }
    public Guid? EmployeeId { get; set; }
    /// <summary>Si es true, el usuario debe cambiar su contraseña en el próximo inicio de sesión.</summary>
    public bool RequirePasswordChangeOnNextLogin { get; set; }
}
