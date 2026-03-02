using AutoMapper;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Services;

public class ShiftService : IShiftService
{
    private readonly IShiftRepository _shiftRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IShiftChangeRequestRepository _changeRequestRepository;
    private readonly IMapper _mapper;

    public ShiftService(IShiftRepository shiftRepository, IEmployeeRepository employeeRepository,
        IShiftChangeRequestRepository changeRequestRepository, IMapper mapper)
    {
        _shiftRepository = shiftRepository;
        _employeeRepository = employeeRepository;
        _changeRequestRepository = changeRequestRepository;
        _mapper = mapper;
    }

    public async Task<ShiftDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _shiftRepository.GetByIdAsync(id, ct);
        return entity == null ? null : _mapper.Map<ShiftDto>(entity);
    }

    public async Task<IReadOnlyList<ShiftDto>> GetByEmployeeAndDateRangeAsync(Guid employeeId, DateTime start, DateTime end, CancellationToken ct = default)
    {
        var entities = await _shiftRepository.GetByEmployeeAndDateRangeAsync(employeeId, start, end, ct);
        return _mapper.Map<List<ShiftDto>>(entities);
    }

    public async Task<IReadOnlyList<ShiftDto>> GetByDateRangeAsync(DateTime start, DateTime end, Guid? employeeId = null, CancellationToken ct = default)
    {
        var entities = await _shiftRepository.GetByDateRangeAsync(start, end, employeeId, ct);
        return _mapper.Map<List<ShiftDto>>(entities);
    }

    public async Task<ShiftDto> CreateAsync(CreateShiftDto dto, CancellationToken ct = default)
    {
        var hasOverlap = await _shiftRepository.HasOverlappingShiftAsync(dto.EmployeeId, dto.StartDateTime, dto.EndDateTime, null, ct);
        if (hasOverlap)
            throw new InvalidOperationException("Existe un turno solapado para este empleado en el rango de fechas indicado.");

        var entity = _mapper.Map<Shift>(dto);
        entity.Id = Guid.NewGuid();
        entity.Status = dto.Source == ShiftSource.Manual ? ShiftStatus.Confirmed : ShiftStatus.PendingConfirmation;
        var created = await _shiftRepository.AddAsync(entity, ct);
        return _mapper.Map<ShiftDto>(created);
    }

    public async Task<ShiftDto> UpdateAsync(Guid id, UpdateShiftDto dto, CancellationToken ct = default)
    {
        var entity = await _shiftRepository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException($"Turno {id} no encontrado");

        var hasOverlap = await _shiftRepository.HasOverlappingShiftAsync(entity.EmployeeId, dto.StartDateTime, dto.EndDateTime, id, ct);
        if (hasOverlap)
            throw new InvalidOperationException("Existe un turno solapado para este empleado en el rango de fechas indicado.");

        entity.StartDateTime = dto.StartDateTime;
        entity.EndDateTime = dto.EndDateTime;
        entity.Status = ShiftStatus.Confirmed;
        await _shiftRepository.UpdateAsync(entity, ct);
        return _mapper.Map<ShiftDto>(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _shiftRepository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException($"Turno {id} no encontrado");
        await _shiftRepository.DeleteAsync(entity, ct);
    }

    public async Task<IReadOnlyList<ShiftDto>> GenerateShiftsAsync(GenerateShiftsDto dto, CancellationToken ct = default)
    {
        var employee = await _employeeRepository.GetByIdWithRoleAsync(dto.EmployeeId, ct)
            ?? throw new InvalidOperationException($"Empleado {dto.EmployeeId} no encontrado");

        var shiftGenerator = new ShiftGenerator();
        var shifts = shiftGenerator.Generate(dto, employee.Cargo);

        var created = new List<Shift>();
        foreach (var (start, end) in shifts)
        {
            var hasOverlap = await _shiftRepository.HasOverlappingShiftAsync(dto.EmployeeId, start, end, null, ct);
            if (hasOverlap) continue;

            var entity = new Shift
            {
                Id = Guid.NewGuid(),
                EmployeeId = dto.EmployeeId,
                StartDateTime = start,
                EndDateTime = end,
                Source = ShiftSource.Auto,
                Status = ShiftStatus.PendingConfirmation
            };
            await _shiftRepository.AddAsync(entity, ct);
            created.Add(entity);
        }

        return _mapper.Map<List<ShiftDto>>(created);
    }

    public async Task<ShiftDto> ConfirmShiftAsync(Guid shiftId, Guid employeeId, CancellationToken ct = default)
    {
        var entity = await _shiftRepository.GetByIdAsync(shiftId, ct)
            ?? throw new InvalidOperationException($"Turno {shiftId} no encontrado");
        if (entity.EmployeeId != employeeId)
            throw new UnauthorizedAccessException("No puede confirmar turnos de otros empleados.");
        entity.Status = ShiftStatus.Confirmed;
        await _shiftRepository.UpdateAsync(entity, ct);
        return _mapper.Map<ShiftDto>(entity);
    }

    private static bool CanSwapWith(string myCargo, string theirCargo)
    {
        return (myCargo, theirCargo) switch
        {
            ("Tech Support 1", "Tech Support 1") => true,
            ("Tech Support 2", "Tech Support 2") => true,
            ("Tech Support 2", "Tech Support 3") => true,
            ("Tech Support 3", "Tech Support 2") => true,
            ("Tech Support 3", "Tech Support 3") => true,
            ("Tech Support Intern", "Tech Support Intern") => true,
            _ => false
        };
    }

    public async Task<IReadOnlyList<EligibleColleagueDto>> GetEligibleColleaguesForSwapAsync(Guid shiftId, Guid employeeId, CancellationToken ct = default)
    {
        var shift = await _shiftRepository.GetByIdWithEmployeeAsync(shiftId, ct)
            ?? throw new InvalidOperationException("Turno no encontrado");
        if (shift.EmployeeId != employeeId)
            throw new UnauthorizedAccessException("No puede solicitar cambios en turnos de otros empleados.");
        var myCargo = shift.Employee?.Cargo?.Nombre ?? "";
        var dayStart = shift.StartDateTime.Date;
        var dayEnd = shift.EndDateTime.Date;
        var allShifts = await _shiftRepository.GetByDateRangeAsync(dayStart, dayEnd.AddDays(1), null, ct);
        var colleagues = allShifts
            .Where(s => s.EmployeeId != employeeId && s.Employee != null)
            .Where(s => CanSwapWith(myCargo, s.Employee!.Cargo?.Nombre ?? ""))
            .Select(s => new EligibleColleagueDto(
                s.EmployeeId,
                s.Employee!.NombreCompleto ?? s.Employee.Email,
                s.Employee.Email,
                s.Employee.Cargo?.Nombre ?? "",
                $"{s.StartDateTime:HH:mm} - {s.EndDateTime:HH:mm}"
            ))
            .DistinctBy(e => e.EmployeeId)
            .ToList();
        return colleagues;
    }

    public async Task<ShiftDto> RequestChangeAsync(Guid shiftId, Guid employeeId, Guid targetEmployeeId, string comment, CancellationToken ct = default)
    {
        var shift = await _shiftRepository.GetByIdWithEmployeeAsync(shiftId, ct)
            ?? throw new InvalidOperationException("Turno no encontrado");
        if (shift.EmployeeId != employeeId)
            throw new UnauthorizedAccessException("No puede solicitar cambios en turnos de otros empleados.");
        var eligible = await GetEligibleColleaguesForSwapAsync(shiftId, employeeId, ct);
        if (!eligible.Any(e => e.EmployeeId == targetEmployeeId))
            throw new InvalidOperationException("El empleado seleccionado no puede intercambiar turnos con usted según las reglas de cargo.");
        var existing = await _changeRequestRepository.GetPendingByShiftIdAsync(shiftId, ct);
        if (existing != null)
            throw new InvalidOperationException("Ya existe una solicitud de cambio pendiente para este turno.");
        var request = new ShiftChangeRequest
        {
            Id = Guid.NewGuid(),
            ShiftId = shiftId,
            RequestedByEmployeeId = employeeId,
            RequestedToEmployeeId = targetEmployeeId,
            Comment = comment ?? "",
            Status = ChangeRequestStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };
        await _changeRequestRepository.AddAsync(request, ct);
        shift.Status = ShiftStatus.ChangeRequested;
        shift.ChangeRequestComment = comment;
        await _shiftRepository.UpdateAsync(shift, ct);
        return _mapper.Map<ShiftDto>(shift);
    }

    public async Task<IReadOnlyList<ShiftChangeRequestDto>> GetPendingChangeRequestsForEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        var requests = await _changeRequestRepository.GetPendingForEmployeeAsync(employeeId, ct);
        return requests
            .Where(r => r.RequestedByEmployeeId.HasValue && r.RequestedToEmployeeId.HasValue)
            .Select(r => new ShiftChangeRequestDto(
                r.Id,
                r.ShiftId,
                r.RequestedByEmployeeId!.Value,
                r.RequestedByEmployee?.NombreCompleto ?? r.RequestedByEmployee?.Email ?? "",
                r.RequestedToEmployeeId!.Value,
                r.RequestedToEmployee?.NombreCompleto ?? r.RequestedToEmployee?.Email ?? "",
                r.Shift.StartDateTime,
                r.Shift.EndDateTime,
                r.Comment,
                r.Status
            ))
            .ToList();
    }

    public async Task<ShiftDto> ApproveChangeRequestAsync(Guid shiftId, Guid confirmingEmployeeId, CancellationToken ct = default)
    {
        var request = await _changeRequestRepository.GetPendingByShiftIdAsync(shiftId, ct)
            ?? throw new InvalidOperationException("Solicitud de cambio no encontrada.");
        if (request.RequestedToEmployeeId != confirmingEmployeeId)
            throw new UnauthorizedAccessException("Solo el empleado con quien se solicita el cambio puede aprobar.");
        var shiftA = await _shiftRepository.GetByIdWithEmployeeAsync(shiftId, ct)!;
        var dayStart = shiftA!.StartDateTime.Date;
        var dayEnd = shiftA.EndDateTime.Date;
        var shiftsB = await _shiftRepository.GetByDateRangeAsync(dayStart, dayEnd.AddDays(1), request.RequestedToEmployeeId, ct);
        var shiftB = shiftsB.FirstOrDefault(s => s.StartDateTime.Date == dayStart);
        if (shiftB == null)
            throw new InvalidOperationException("El empleado no tiene turno ese día para intercambiar.");
        (shiftA.EmployeeId, shiftB.EmployeeId) = (shiftB.EmployeeId, shiftA.EmployeeId);
        shiftA.Status = ShiftStatus.Confirmed;
        shiftB.Status = ShiftStatus.Confirmed;
        shiftA.ChangeRequestComment = null;
        shiftB.ChangeRequestComment = null;
        await _shiftRepository.UpdateAsync(shiftA, ct);
        await _shiftRepository.UpdateAsync(shiftB, ct);
        request.Status = ChangeRequestStatus.Approved;
        request.ReviewedAt = DateTime.UtcNow;
        await _changeRequestRepository.UpdateAsync(request, ct);
        return _mapper.Map<ShiftDto>(shiftA);
    }

    public async Task<ShiftDto> RejectChangeRequestAsync(Guid shiftId, Guid rejectingEmployeeId, CancellationToken ct = default)
    {
        var request = await _changeRequestRepository.GetPendingByShiftIdAsync(shiftId, ct)
            ?? throw new InvalidOperationException("Solicitud de cambio no encontrada.");
        if (request.RequestedToEmployeeId != rejectingEmployeeId)
            throw new UnauthorizedAccessException("Solo el empleado con quien se solicita el cambio puede rechazar.");
        var shift = await _shiftRepository.GetByIdAsync(shiftId, ct)!;
        shift!.Status = ShiftStatus.PendingConfirmation;
        shift.ChangeRequestComment = null;
        await _shiftRepository.UpdateAsync(shift, ct);
        request.Status = ChangeRequestStatus.Rejected;
        request.ReviewedAt = DateTime.UtcNow;
        await _changeRequestRepository.UpdateAsync(request, ct);
        return _mapper.Map<ShiftDto>(shift);
    }

    public async Task<IReadOnlyList<ShiftDto>> GetPendingConfirmationAsync(DateTime? start = null, DateTime? end = null, Guid? employeeId = null, CancellationToken ct = default)
    {
        var startDate = start ?? DateTime.Today.AddMonths(-1);
        var endDate = end ?? DateTime.Today.AddMonths(1);
        var entities = await _shiftRepository.GetByDateRangeAsync(startDate, endDate, employeeId, ct);
        var pending = entities.Where(s => s.Status == ShiftStatus.PendingConfirmation).ToList();
        return _mapper.Map<List<ShiftDto>>(pending);
    }

    public async Task<OnDutyDto> GetCurrentlyOnDutyAsync(CancellationToken ct = default)
    {
        var colombiaTz = GetColombiaTimeZone();
        var colombiaNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, colombiaTz);

        const int serviceStartHour = 8;
        const int serviceEndHour = 22;

        var isWithinServiceHours = colombiaNow.Hour >= serviceStartHour && colombiaNow.Hour < serviceEndHour;

        if (!isWithinServiceHours)
        {
            return new OnDutyDto(false, "Fuera del horario de atención", [], [], colombiaNow);
        }

        var windowStart = colombiaNow;
        var windowEnd = colombiaNow.AddMinutes(1);
        var shifts = await _shiftRepository.GetByDateRangeAsync(windowStart, windowEnd, null, ct);
        var onDutyShifts = shifts.Where(s => s.Status == ShiftStatus.Confirmed).ToList();
        var names = onDutyShifts.Select(s => s.Employee.NombreCompleto).Distinct().OrderBy(n => n).ToList();
        var employees = onDutyShifts
            .Select(s => new OnDutyEmployeeDto(
                s.Employee.NombreCompleto,
                s.Employee.Cargo?.Nombre ?? "—",
                s.StartDateTime,
                s.EndDateTime
            ))
            .DistinctBy(e => e.Name)
            .OrderBy(e => e.Name)
            .ToList();

        if (names.Count == 0)
        {
            return new OnDutyDto(true, "Fuera del horario de atención", [], [], colombiaNow);
        }

        return new OnDutyDto(true, "En turno ahora", names, employees, colombiaNow);
    }

    private static TimeZoneInfo GetColombiaTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
        }
    }
}
