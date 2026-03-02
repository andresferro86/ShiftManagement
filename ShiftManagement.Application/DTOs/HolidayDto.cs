namespace ShiftManagement.Application.DTOs;

public record HolidayDto(Guid Id, DateTime Date, string Description);

public record CreateHolidayDto(DateTime Date, string Description);
