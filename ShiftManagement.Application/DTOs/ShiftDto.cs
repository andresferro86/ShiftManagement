using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.DTOs;

public record ShiftDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNombre,
    DateTime StartDateTime,
    DateTime EndDateTime,
    ShiftSource Source,
    ShiftStatus Status,
    string? ChangeRequestComment
);

public record CreateShiftDto(
    Guid EmployeeId,
    DateTime StartDateTime,
    DateTime EndDateTime,
    ShiftSource Source = ShiftSource.Manual
);

public record UpdateShiftDto(
    DateTime StartDateTime,
    DateTime EndDateTime
);

public record GenerateShiftsDto(
    Guid EmployeeId,
    DateTime StartDate,
    DateTime EndDate,
    string RotationPattern = "6x1"  // 6 días trabajo, 1 descanso
);

public record SurchargeResultDto(
    double HorasDiurnas,
    double HorasNocturnas,
    double HorasDominicales,
    double HorasDominicalesNocturnas
);
