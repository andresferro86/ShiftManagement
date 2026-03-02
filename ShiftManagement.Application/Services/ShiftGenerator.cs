using ShiftManagement.Application.DTOs;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Services;

/// <summary>
/// Genera turnos según patrones de rotación (6x1, 4x3, etc.)
/// </summary>
public class ShiftGenerator
{
    public List<(DateTime Start, DateTime End)> Generate(GenerateShiftsDto dto, Role role)
    {
        var result = new List<(DateTime Start, DateTime End)>();
        var (workDays, restDays) = ParseRotationPattern(dto.RotationPattern);

        var current = dto.StartDate.Date;
        var end = dto.EndDate.Date;
        var shiftDuration = TimeSpan.FromHours(role.ShiftDurationHours);
        var cycleLength = workDays + restDays;

        var startOffset = (current - dto.StartDate.Date).Days;
        var dayIndex = ((startOffset % cycleLength) + cycleLength) % cycleLength;

        while (current <= end)
        {
            var isWorkDay = dayIndex < workDays;
            if (isWorkDay)
            {
                var shiftStart = current.AddHours(6);
                var shiftEnd = shiftStart.Add(shiftDuration);
                result.Add((shiftStart, shiftEnd));
            }

            dayIndex = (dayIndex + 1) % cycleLength;
            current = current.AddDays(1);
        }

        return result;
    }

    private static (int WorkDays, int RestDays) ParseRotationPattern(string pattern)
    {
        var parts = pattern.ToLowerInvariant().Split('x');
        if (parts.Length != 2)
            return (6, 1);

        return (
            int.TryParse(parts[0].Trim(), out var w) ? w : 6,
            int.TryParse(parts[1].Trim(), out var r) ? r : 1
        );
    }
}
