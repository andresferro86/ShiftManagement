using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.DTOs;

public record ShiftChangeRequestDto(
    Guid Id,
    Guid ShiftId,
    Guid RequestedByEmployeeId,
    string RequestedByNombre,
    Guid RequestedToEmployeeId,
    string RequestedToNombre,
    DateTime ShiftStart,
    DateTime ShiftEnd,
    string Comment,
    ChangeRequestStatus Status
);

public record EligibleColleagueDto(Guid EmployeeId, string NombreCompleto, string Email, string CargoNombre, string ShiftTime);
