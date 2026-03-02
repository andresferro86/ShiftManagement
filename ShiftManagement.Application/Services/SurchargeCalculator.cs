using Microsoft.Extensions.Logging;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Application.Models;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Services;

public class SurchargeCalculator : ISurchargeCalculator
{
    /// <summary>Hora nocturna: 19:00 - 06:00 (regla para recargos).</summary>
    private static readonly TimeSpan NightStart = new(19, 0, 0);
    private static readonly TimeSpan NightEnd = new(6, 0, 0);
    private readonly IHolidayRepository _holidayRepository;
    private readonly ILogger<SurchargeCalculator> _logger;

    public SurchargeCalculator(IHolidayRepository holidayRepository, ILogger<SurchargeCalculator> logger)
    {
        _holidayRepository = holidayRepository;
        _logger = logger;
    }

    public async Task<SurchargeResult> CalculateAsync(Shift shift, Role role, CancellationToken ct = default)
    {
        return await CalculateAsync(shift.StartDateTime, shift.EndDateTime, role, ct);
    }

    public async Task<SurchargeResult> CalculateAsync(DateTime start, DateTime end, Role role, CancellationToken ct = default)
    {
        var result = new SurchargeResult();
        var segments = SplitIntoSegments(start, end, NightStart, NightEnd);

        var holidays = await _holidayRepository.GetHolidaysInRangeAsync(start.Date, end.Date, ct);
        var holidayDates = holidays.Select(h => h.Date.Date).ToHashSet();

        foreach (var (segmentStart, segmentEnd) in segments)
        {
            var segmentDuration = (segmentEnd - segmentStart).TotalHours;
            var isSunday = segmentStart.DayOfWeek == DayOfWeek.Sunday;
            var isHoliday = holidayDates.Contains(segmentStart.Date) && role.AppliesHolidayRecargo;
            var isSundayOrHoliday = (isSunday && role.AppliesSundayRecargo) || isHoliday;

            // Dominical nocturno: domingo/festivo entre 19:00 y 23:59 del mismo día
            var isSundayNight = isSundayOrHoliday && IsInSundayNightWindow(segmentStart, segmentEnd);
            // Dominical: domingo/festivo entre 00:00 y 18:59
            var isSundayDay = isSundayOrHoliday && !isSundayNight;
            // Nocturno: 19:00 - 06:00 en días hábiles
            var isNight = !isSundayOrHoliday && IsSegmentNightTime(segmentStart, segmentEnd, NightStart, NightEnd);

            if (isSundayNight)
            {
                result.HorasDominicalesNocturnas += segmentDuration;
                result.SurchargeSegments.Add((segmentStart, segmentEnd));
            }
            else if (isSundayDay)
            {
                result.HorasDominicales += segmentDuration;
                result.SurchargeSegments.Add((segmentStart, segmentEnd));
            }
            else if (isNight)
            {
                result.HorasNocturnas += segmentDuration;
                result.SurchargeSegments.Add((segmentStart, segmentEnd));
            }
            else
            {
                result.HorasDiurnas += segmentDuration;
            }
        }

        _logger.LogDebug("Surcharge calculated: Diurnas={Diurnas}, Nocturnas={Nocturnas}, Dominicales={Dominicales}, DomNocturnas={DomNocturnas}",
            result.HorasDiurnas, result.HorasNocturnas, result.HorasDominicales, result.HorasDominicalesNocturnas);

        return result;
    }

    /// <summary>
    /// Divide el turno en segmentos cuando cruza medianoche o límites de horario nocturno.
    /// Cada segmento es homogéneo: totalmente diurno o totalmente nocturno.
    /// </summary>
    private static List<(DateTime Start, DateTime End)> SplitIntoSegments(
        DateTime start, DateTime end, TimeSpan nightStart, TimeSpan nightEnd)
    {
        var segments = new List<(DateTime Start, DateTime End)>();
        var current = start;

        while (current < end)
        {
            var segmentEnd = end;

            // Cruce de medianoche
            var midnight = current.Date.AddDays(1);
            if (current.Date != end.Date && end > midnight)
            {
                segmentEnd = midnight;
            }

            // Cruce de inicio horario nocturno (ej: 21:00)
            var nightStartToday = current.Date.Add(nightStart);
            if (current < nightStartToday && segmentEnd > nightStartToday)
            {
                segmentEnd = nightStartToday;
            }

            // Cruce de fin horario nocturno (ej: 06:00) - puede ser al día siguiente si cruza medianoche
            var nightEndToday = nightEnd >= nightStart
                ? current.Date.Add(nightEnd)
                : current.Date.AddDays(1).Add(nightEnd);

            if (current < nightEndToday && segmentEnd > nightEndToday)
            {
                segmentEnd = nightEndToday;
            }

            segments.Add((current, segmentEnd));
            current = segmentEnd;
        }

        return segments;
    }

    /// <summary>
    /// Dominical nocturno: domingo/festivo entre 19:00 y 23:59 del mismo día.
    /// </summary>
    private static bool IsInSundayNightWindow(DateTime start, DateTime end)
    {
        var startTime = start.TimeOfDay;
        return startTime >= NightStart; // 19:00 en adelante del mismo día
    }

    /// <summary>
    /// Determina si un segmento está dentro del horario nocturno.
    /// Los segmentos se dividen en límites, por lo que cada uno es homogéneo.
    /// </summary>
    private static bool IsSegmentNightTime(DateTime start, DateTime end, TimeSpan nightStart, TimeSpan nightEnd)
    {
        var startTime = start.TimeOfDay;

        if (nightEnd < nightStart) // Cruza medianoche (ej: 21:00 - 06:00)
        {
            // Noche: [21:00, 24:00) U [00:00, 06:00)
            return startTime >= nightStart || startTime < nightEnd;
        }
        else
        {
            return startTime >= nightStart && startTime < nightEnd;
        }
    }
}
