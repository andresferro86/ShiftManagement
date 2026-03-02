using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Application.Models;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Infrastructure.Services;

public class PayrollExcelService : IPayrollExcelService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IShiftRepository _shiftRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly ISurchargeCalculator _surchargeCalculator;
    private readonly ILogger<PayrollExcelService> _logger;

    public PayrollExcelService(
        IEmployeeRepository employeeRepository,
        IShiftRepository shiftRepository,
        IHolidayRepository holidayRepository,
        ISurchargeCalculator surchargeCalculator,
        ILogger<PayrollExcelService> logger)
    {
        _employeeRepository = employeeRepository;
        _shiftRepository = shiftRepository;
        _holidayRepository = holidayRepository;
        _surchargeCalculator = surchargeCalculator;
        _logger = logger;
    }

    public async Task<byte[]> GenerateReportAsync(Guid employeeId, DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        var employee = await _employeeRepository.GetByIdWithRoleAsync(employeeId, ct)
            ?? throw new InvalidOperationException($"Empleado {employeeId} no encontrado");

        var shifts = await _shiftRepository.GetByEmployeeAndDateRangeAsync(employeeId, startDate, endDate, ct);
        var shiftDetails = new List<ShiftDetailRow>();

        foreach (var shift in shifts)
        {
            var surcharge = await _surchargeCalculator.CalculateAsync(shift, employee.Cargo, ct);
            var justification = BuildJustification(surcharge);
            var dayOfWeek = shift.StartDateTime.DayOfWeek;
            var isWeekend = dayOfWeek == DayOfWeek.Saturday || dayOfWeek == DayOfWeek.Sunday;

            var isHoliday = await _holidayRepository.IsHolidayAsync(shift.StartDateTime.Date, ct);
            shiftDetails.Add(new ShiftDetailRow
            {
                Fecha = shift.StartDateTime,
                EsLunesAViernes = dayOfWeek >= DayOfWeek.Monday && dayOfWeek <= DayOfWeek.Friday,
                EsSabado = dayOfWeek == DayOfWeek.Saturday,
                EsDomingoOFestivo = dayOfWeek == DayOfWeek.Sunday || isHoliday,
                HoraInicio = shift.StartDateTime,
                HoraFin = shift.EndDateTime,
                Justificacion = justification,
                Observaciones = string.Empty
            });
        }

        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var templatePath = Path.Combine(baseDir, "Templates", "Reporte Horas Suplementarias.xlsx");
        XLWorkbook workbook;

        if (File.Exists(templatePath))
        {
            using var stream = File.OpenRead(templatePath);
            workbook = new XLWorkbook(stream);
        }
        else
        {
            _logger.LogWarning("Plantilla no encontrada en {Path}, creando documento desde cero", templatePath);
            workbook = new XLWorkbook();
            workbook.AddWorksheet("Reporte");
        }

        var ws = workbook.Worksheet(1);

        ws.Cell("B5").Value = employee.NombreCompleto;
        ws.Cell("H5").Value = employee.Documento;
        ws.Cell("J5").Value = employee.Cargo.Nombre;
        ws.Cell("B7").Value = employee.Proyecto;
        ws.Cell("H7").Value = employee.Area;
        ws.Cell("J7").Value = employee.Lider;

        var row = 12;
        foreach (var detail in shiftDetails)
        {
            ws.Cell(row, 2).Value = detail.Fecha.ToString("dd/MM/yyyy");
            ws.Cell(row, 3).Value = detail.EsLunesAViernes ? "X" : "";
            ws.Cell(row, 4).Value = detail.EsSabado ? "X" : "";
            ws.Cell(row, 5).Value = detail.EsDomingoOFestivo ? "X" : "";
            ws.Cell(row, 6).Value = detail.HoraInicio.ToString("HH:mm");
            ws.Cell(row, 7).Value = detail.HoraFin.ToString("HH:mm");
            ws.Cell(row, 9).Value = detail.Justificacion;
            ws.Cell(row, 10).Value = detail.Observaciones;
            row++;
        }

        using var ms = new MemoryStream();
        workbook.SaveAs(ms, false);
        return ms.ToArray();
    }

    private static string BuildJustification(SurchargeResult surcharge)
    {
        var parts = new List<string>();
        if (surcharge.HorasNocturnas > 0) parts.Add("Recargo nocturno");
        if (surcharge.HorasDominicales > 0) parts.Add("Recargo dominical");
        if (surcharge.HorasDominicalesNocturnas > 0) parts.Add("Recargo dominical nocturno");
        return parts.Count > 0 ? string.Join(" / ", parts) : "Horas ordinarias";
    }

    private class ShiftDetailRow
    {
        public DateTime Fecha { get; set; }
        public bool EsLunesAViernes { get; set; }
        public bool EsSabado { get; set; }
        public bool EsDomingoOFestivo { get; set; }
        public DateTime HoraInicio { get; set; }
        public DateTime HoraFin { get; set; }
        public string Justificacion { get; set; } = string.Empty;
        public string Observaciones { get; set; } = string.Empty;
    }
}
