namespace ShiftManagement.Application.DTOs;

public record EmployeeDto(
    Guid Id,
    string Documento,
    string NombreCompleto,
    string Email,
    Guid CargoId,
    string CargoNombre,
    string Area,
    string Proyecto,
    string Lider,
    bool Activo,
    bool ProfileCompleted
);

public record CreateEmployeeDto(
    string Documento,
    string NombreCompleto,
    string Email,
    Guid CargoId,
    string Area,
    string Proyecto,
    string Lider,
    bool Activo = true
);

public record UpdateEmployeeDto(
    string Documento,
    string NombreCompleto,
    string Email,
    Guid CargoId,
    string Area,
    string Proyecto,
    string Lider,
    bool Activo
);

/// <summary>Datos que el empleado puede completar en su primer inicio de sesión (solo admin puede cambiar email y cargo).</summary>
public record CompleteProfileDto(
    string Documento,
    string NombreCompleto,
    string Area,
    string Proyecto
);
