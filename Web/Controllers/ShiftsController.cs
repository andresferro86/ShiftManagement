using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;

namespace ShiftManagement.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ShiftsController : ControllerBase
{
    private readonly IShiftService _service;

    public ShiftsController(IShiftService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShiftDto>>> GetByDateRange(
        [FromQuery] DateTime start, [FromQuery] DateTime end,
        [FromQuery] Guid? employeeId, CancellationToken ct)
    {
        var result = await _service.GetByDateRangeAsync(start, end, employeeId, ct);
        return Ok(result);
    }

    [HttpGet("pending")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<ShiftDto>>> GetPendingConfirmation(
        [FromQuery] DateTime? start, [FromQuery] DateTime? end,
        [FromQuery] Guid? employeeId, CancellationToken ct)
    {
        var result = await _service.GetPendingConfirmationAsync(start, end, employeeId, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ShiftDto>> GetById(Guid id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ShiftDto>> Create([FromBody] CreateShiftDto dto, CancellationToken ct)
    {
        var result = await _service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ShiftDto>> Update(Guid id, [FromBody] UpdateShiftDto dto, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, dto, ct);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("generate")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IReadOnlyList<ShiftDto>>> Generate([FromBody] GenerateShiftsDto dto, CancellationToken ct)
    {
        var result = await _service.GenerateShiftsAsync(dto, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<ActionResult<ShiftDto>> Confirm(Guid id, [FromQuery] Guid employeeId, CancellationToken ct)
    {
        var result = await _service.ConfirmShiftAsync(id, employeeId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/request-change")]
    public async Task<ActionResult<ShiftDto>> RequestChange(Guid id, [FromBody] RequestChangeDto dto, CancellationToken ct)
    {
        var result = await _service.RequestChangeAsync(id, dto.EmployeeId, dto.TargetEmployeeId, dto.Comment ?? "", ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}/eligible-colleagues")]
    public async Task<ActionResult<IReadOnlyList<EligibleColleagueDto>>> GetEligibleColleagues(Guid id, [FromQuery] Guid employeeId, CancellationToken ct)
    {
        var result = await _service.GetEligibleColleaguesForSwapAsync(id, employeeId, ct);
        return Ok(result);
    }

    [HttpGet("change-requests/pending")]
    public async Task<ActionResult<IReadOnlyList<ShiftChangeRequestDto>>> GetPendingChangeRequests([FromQuery] Guid employeeId, CancellationToken ct)
    {
        var result = await _service.GetPendingChangeRequestsForEmployeeAsync(employeeId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/approve-change")]
    public async Task<ActionResult<ShiftDto>> ApproveChange(Guid id, [FromQuery] Guid employeeId, CancellationToken ct)
    {
        var result = await _service.ApproveChangeRequestAsync(id, employeeId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/reject-change")]
    public async Task<ActionResult<ShiftDto>> RejectChange(Guid id, [FromQuery] Guid employeeId, CancellationToken ct)
    {
        var result = await _service.RejectChangeRequestAsync(id, employeeId, ct);
        return Ok(result);
    }
}

public record RequestChangeDto(Guid EmployeeId, Guid TargetEmployeeId, string? Comment);
