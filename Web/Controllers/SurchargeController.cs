using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;

namespace ShiftManagement.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SurchargeController : ControllerBase
{
    private readonly ISurchargeCalculator _calculator;
    private readonly IShiftRepository _shiftRepository;
    private readonly ISurchargeReportService _reportService;

    public SurchargeController(
        ISurchargeCalculator calculator,
        IShiftRepository shiftRepository,
        ISurchargeReportService reportService)
    {
        _calculator = calculator;
        _shiftRepository = shiftRepository;
        _reportService = reportService;
    }

    [HttpGet("shift/{shiftId:guid}")]
    public async Task<ActionResult<SurchargeResultDto>> CalculateForShift(Guid shiftId, CancellationToken ct)
    {
        var shift = await _shiftRepository.GetByIdWithEmployeeAsync(shiftId, ct);
        if (shift == null || shift.Employee?.Cargo == null) return NotFound();

        var result = await _calculator.CalculateAsync(shift, shift.Employee.Cargo, ct);
        return Ok(new SurchargeResultDto(
            result.HorasDiurnas,
            result.HorasNocturnas,
            result.HorasDominicales,
            result.HorasDominicalesNocturnas
        ));
    }

    [HttpGet("report")]
    public async Task<ActionResult<SurchargeReportDto>> GetReport(
        [FromQuery] Guid employeeId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken ct)
    {
        var report = await _reportService.GetReportAsync(employeeId, year, month, ct);
        if (report == null) return NotFound();
        return Ok(report);
    }

    [HttpGet("report/pdf")]
    public async Task<IActionResult> DownloadPdf(
        [FromQuery] Guid employeeId,
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] bool includeSignature = false,
        CancellationToken ct = default)
    {
        var bytes = await _reportService.GeneratePdfAsync(employeeId, year, month, includeSignature, ct);
        if (bytes.Length == 0) return NotFound();
        var fileName = $"Reporte_Horas_Suplementarias_{year}_{month:D2}.pdf";
        return File(bytes, "application/pdf", fileName);
    }
}
