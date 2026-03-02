namespace ShiftManagement.Application.DTOs;

/// <summary>Empleado en turno con detalles (rol y horario).</summary>
public record OnDutyEmployeeDto(
    string Name,
    string Role,
    DateTime StartTime,
    DateTime EndTime
);
