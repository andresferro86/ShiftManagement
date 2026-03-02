namespace ShiftManagement.Domain.Entities;

public class Employee
{
    public Guid Id { get; set; }
    public string Documento { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Guid CargoId { get; set; }
    public string Area { get; set; } = string.Empty;
    public string Proyecto { get; set; } = string.Empty;
    public string Lider { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    /// <summary>Si el empleado completó su perfil en el primer inicio de sesión.</summary>
    public bool ProfileCompleted { get; set; }
    /// <summary>Firma del empleado en formato PNG para documentos PDF.</summary>
    public byte[]? SignatureImage { get; set; }

    public Role Cargo { get; set; } = null!;
    public ICollection<Shift> Shifts { get; set; } = new List<Shift>();
}
