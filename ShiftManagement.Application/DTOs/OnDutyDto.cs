namespace ShiftManagement.Application.DTOs;

public record OnDutyDto(
    bool IsWithinServiceHours,
    string Message,
    IReadOnlyList<string> OnDutyEmployeeNames,
    IReadOnlyList<OnDutyEmployeeDto> OnDutyEmployees,
    DateTime ColombiaTime
);
