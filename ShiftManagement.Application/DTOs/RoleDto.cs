namespace ShiftManagement.Application.DTOs;

public record RoleDto(
    Guid Id,
    string Nombre,
    int ShiftDurationHours,
    TimeSpan NightStartTime,
    TimeSpan NightEndTime,
    bool AppliesSundayRecargo,
    bool AppliesHolidayRecargo,
    TimeSpan? MaxEndTime,
    bool WorksOnSundays,
    bool WorksOnHolidays
);

public record CreateRoleDto(
    string Nombre,
    int ShiftDurationHours,
    TimeSpan NightStartTime,
    TimeSpan NightEndTime,
    bool AppliesSundayRecargo,
    bool AppliesHolidayRecargo,
    TimeSpan? MaxEndTime = null,
    bool WorksOnSundays = true,
    bool WorksOnHolidays = true
);

public record UpdateRoleDto(
    string Nombre,
    int ShiftDurationHours,
    TimeSpan NightStartTime,
    TimeSpan NightEndTime,
    bool AppliesSundayRecargo,
    bool AppliesHolidayRecargo,
    TimeSpan? MaxEndTime = null,
    bool WorksOnSundays = true,
    bool WorksOnHolidays = true
);
