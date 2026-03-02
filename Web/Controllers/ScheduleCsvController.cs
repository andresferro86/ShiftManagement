using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Web.Controllers;

/// <summary>
/// Exportar/importar turnos en CSV (mismo formato que MOCalendar Python).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ScheduleCsvController : ControllerBase
{
    private readonly IShiftService _shiftService;
    private readonly IEmployeeRepository _employeeRepo;
    private static readonly string[] CargoOrder = { "Tech Support 3", "Tech Support 2", "Tech Support 1", "Tech Support Intern" };
    private static readonly string[] DayNames = { "Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb" };

    public ScheduleCsvController(IShiftService shiftService, IEmployeeRepository employeeRepo)
    {
        _shiftService = shiftService;
        _employeeRepo = employeeRepo;
    }

    /// <summary>Exporta el horario del mes como CSV (Calendario general).</summary>
    [HttpGet("export")]
    public async Task<IActionResult> ExportCsv([FromQuery] string month, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(month) || month.Length < 7) return BadRequest("Parámetro month (yyyy-MM) requerido.");
        var parts = month.Trim().Split('-');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var year) || !int.TryParse(parts[1], out var m) || m < 1 || m > 12)
            return BadRequest("month debe ser yyyy-MM.");
        var start = new DateTime(year, m, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var employees = (await _employeeRepo.GetActiveEmployeesAsync(ct))
            .Where(e => (e.Cargo?.Nombre ?? "").Contains("Tech Support"))
            .OrderBy(e => Array.IndexOf(CargoOrder, e.Cargo?.Nombre ?? ""))
            .ThenBy(e => e.NombreCompleto)
            .ToList();
        var shifts = (await _shiftService.GetByDateRangeAsync(start, end.AddDays(1), null, ct)).ToList();

        var sb = new StringBuilder();
        var header = new List<string> { "Especialista", "Cargo" };
        var days = Enumerable.Range(0, (int)(end - start).TotalDays + 1).Select(i => start.AddDays(i)).ToList();
        foreach (var d in days)
            header.Add($"{d.Day} {DayNames[(int)d.DayOfWeek]}");
        sb.AppendLine(string.Join(",", header.Select(EscapeCsv)));

        foreach (var emp in employees)
        {
            var row = new List<string>
            {
                string.IsNullOrWhiteSpace(emp.NombreCompleto) ? emp.Email : emp.NombreCompleto,
                emp.Cargo?.Nombre ?? ""
            };
            foreach (var d in days)
            {
                var shift = shifts.FirstOrDefault(s => s.EmployeeId == emp.Id && s.StartDateTime.Date == d.Date);
                if (shift == null)
                    row.Add("--");
                else
                    row.Add($"{FormatTimeDisplay(shift.StartDateTime)} - {FormatTimeDisplay(shift.EndDateTime)}");
            }
            sb.AppendLine(string.Join(",", row.Select(EscapeCsv)));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"horario_mes_{year}-{m:D2}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    /// <summary>Importa turnos desde CSV y sobrescribe el período indicado (solo Admin).</summary>
    [HttpPost("import")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ImportCsv(
        [FromForm] IFormFile? file,
        [FromForm] string viewMode,
        [FromForm] string dateOrMonth,
        CancellationToken ct = default)
    {
        if (file == null || file.Length == 0 || !file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return Redirect("/schedule?import_csv_err=" + Uri.EscapeDataString("Seleccione un archivo CSV."));

        var (start, end) = ParseRange(viewMode, dateOrMonth);
        var days = Enumerable.Range(0, (int)(end - start).TotalDays + 1).Select(i => start.AddDays(i)).ToList();

        using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
        var lines = new List<string>();
        while (await reader.ReadLineAsync(ct) is { } line) lines.Add(line);
        if (lines.Count < 2) return Redirect("/schedule?import_csv_err=" + Uri.EscapeDataString("El CSV está vacío o solo tiene encabezado."));
        var headerCols = ParseCsvLine(lines[0]);
        var numDayCols = headerCols.Count - 2;
        if (numDayCols <= 0 || numDayCols != days.Count)
            return Redirect("/schedule?import_csv_err=" + Uri.EscapeDataString("El CSV no coincide con el período (columnas de días)."));

        var employees = (await _employeeRepo.GetActiveEmployeesAsync(ct))
            .Where(e => (e.Cargo?.Nombre ?? "").Contains("Tech Support"))
            .ToList();
        var nameToEmployee = employees.ToDictionary(e => (e.NombreCompleto ?? e.Email ?? "").Trim(), e => e, StringComparer.OrdinalIgnoreCase);
        foreach (var e in employees)
            if (!string.IsNullOrWhiteSpace(e.Email)) nameToEmployee.TryAdd(e.Email.Trim(), e);

        var shiftsInRange = (await _shiftService.GetByDateRangeAsync(start, end.AddDays(1), null, ct)).ToList();
        var techIds = employees.Select(e => e.Id).ToHashSet();
        foreach (var s in shiftsInRange.Where(s => techIds.Contains(s.EmployeeId)))
        {
            await _shiftService.DeleteAsync(s.Id, ct);
        }

        var applied = 0;
        for (var i = 1; i < lines.Count; i++)
        {
            var cols = ParseCsvLine(lines[i]);
            if (cols.Count < 2) continue;
            var nombre = (cols[0] ?? "").Trim();
            if (!nameToEmployee.TryGetValue(nombre, out var emp)) continue;
            for (var j = 0; j < days.Count && j + 2 < cols.Count; j++)
            {
                var cell = (cols[j + 2] ?? "").Trim();
                if (string.IsNullOrEmpty(cell) || cell == "--") continue;
                var timeValue = ParseDisplayTimeToValue(cell);
                if (timeValue == null) continue;
                var day = days[j];
                var startDt = day.Date.Add(timeValue.Value);
                var endDt = startDt.AddHours(8);
                if (endDt > day.Date.AddHours(22)) endDt = day.Date.AddHours(22);
                await _shiftService.CreateAsync(new CreateShiftDto(emp.Id, startDt, endDt, ShiftSource.Manual), ct);
                applied++;
            }
        }

        return Redirect($"/schedule?import_csv_ok={applied}");
    }

    private static (DateTime Start, DateTime End) ParseRange(string viewMode, string dateOrMonth)
    {
        var today = DateTime.Today;
        if (string.IsNullOrWhiteSpace(dateOrMonth))
            dateOrMonth = viewMode == "month" ? today.ToString("yyyy-MM") : today.ToString("yyyy-MM-dd");

        if (viewMode == "month" && dateOrMonth.Length >= 7)
        {
            var p = dateOrMonth.Trim().Split('-');
            if (p.Length >= 2 && int.TryParse(p[0], out var y) && int.TryParse(p[1], out var m))
            {
                var start = new DateTime(y, m, 1);
                return (start, start.AddMonths(1).AddDays(-1));
            }
        }

        if (DateTime.TryParse(dateOrMonth, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            if (viewMode == "day") return (d.Date, d.Date);
            if (viewMode == "month")
            {
                var start = new DateTime(d.Year, d.Month, 1);
                return (start, start.AddMonths(1).AddDays(-1));
            }
            var startOfWeek = d.Date.AddDays(-(int)d.DayOfWeek + (int)DayOfWeek.Monday);
            if (d.DayOfWeek == DayOfWeek.Sunday) startOfWeek = startOfWeek.AddDays(-7);
            return (startOfWeek, startOfWeek.AddDays(6));
        }

        return (today, today);
    }

    private static string EscapeCsv(string? s)
    {
        if (s == null) return "\"\"";
        if (s.Contains(',') || s.Contains('"') || s.Contains('\n')) return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    private static string FormatTimeDisplay(DateTime dt)
    {
        var h = dt.Hour;
        var m = dt.Minute;
        if (h == 14 && m == 0) return "2:00 p.m.";
        if (h == 12 && m == 0) return "12:00 p.m.";
        if (h < 12) return $"{h}:{m:D2} a.m.";
        return $"{h - 12}:{m:D2} p.m.";
    }

    private static TimeSpan? ParseDisplayTimeToValue(string s)
    {
        if (string.IsNullOrWhiteSpace(s) || s == "--") return null;
        s = s.Trim();
        if (s.Contains(" - ")) s = s.Split(" - ")[0].Trim();
        var lower = s.ToLowerInvariant();
        if (lower.EndsWith(" a.m.") || lower.EndsWith(" a.m"))
        {
            var part = lower.Replace(" a.m.", "").Replace(" a.m", "").Trim();
            if (part.Contains(':')) return ParseHhMm(part);
            if (int.TryParse(part, out var h)) return new TimeSpan(h, 0, 0);
        }
        if (lower.EndsWith(" p.m.") || lower.EndsWith(" p.m"))
        {
            var part = lower.Replace(" p.m.", "").Replace(" p.m", "").Trim();
            if (part.Contains(':'))
            {
                var span = ParseHhMm(part);
                if (span.HasValue && span.Value.Hours < 12) return span.Value.Add(TimeSpan.FromHours(12));
                return span;
            }
            if (int.TryParse(part, out var h)) return new TimeSpan(h == 12 ? 12 : h + 12, 0, 0);
        }
        return ParseHhMm(s);
    }

    private static TimeSpan? ParseHhMm(string s)
    {
        var p = s.Split(':');
        if (p.Length >= 2 && int.TryParse(p[0], out var h) && int.TryParse(p[1], out var m))
            return new TimeSpan(h, m, 0);
        return null;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else inQuotes = !inQuotes;
            }
            else if ((c == ',' && !inQuotes) || c == '\n' || c == '\r')
            {
                result.Add(current.ToString());
                current.Clear();
                if (c == '\n' || c == '\r') break;
            }
            else
                current.Append(c);
        }
        result.Add(current.ToString());
        return result;
    }
}
