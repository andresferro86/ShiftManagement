using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftManagement.Application.Interfaces;

namespace ShiftManagement.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PayrollController : ControllerBase
{
    private readonly IPayrollExcelService _service;

    public PayrollController(IPayrollExcelService service)
    {
        _service = service;
    }

    [HttpGet("export")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Export(
        [FromQuery] Guid employeeId,
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        CancellationToken ct)
    {
        var bytes = await _service.GenerateReportAsync(employeeId, startDate, endDate, ct);
        var fileName = $"Reporte_{startDate:yyyy-MM}_{endDate:yyyy-MM}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
