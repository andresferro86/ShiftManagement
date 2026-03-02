using AutoMapper;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _repository;
    private readonly IMapper _mapper;

    public EmployeeService(IEmployeeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdWithRoleAsync(id, ct);
        return entity == null ? null : _mapper.Map<EmployeeDto>(entity);
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _repository.GetAllAsync(ct);
        return _mapper.Map<IReadOnlyList<EmployeeDto>>(entities);
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct = default)
    {
        var entity = _mapper.Map<Employee>(dto);
        entity.Id = Guid.NewGuid();
        entity.ProfileCompleted = !string.IsNullOrWhiteSpace(dto.Documento) && !string.IsNullOrWhiteSpace(dto.NombreCompleto);
        var created = await _repository.AddAsync(entity, ct);
        return _mapper.Map<EmployeeDto>(created);
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeDto dto, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdWithRoleAsync(id, ct)
            ?? throw new InvalidOperationException($"Empleado {id} no encontrado");
        _mapper.Map(dto, entity);
        await _repository.UpdateAsync(entity, ct);
        return _mapper.Map<EmployeeDto>(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException($"Empleado {id} no encontrado");
        await _repository.DeleteAsync(entity, ct);
    }

    public async Task CompleteProfileAsync(Guid employeeId, CompleteProfileDto dto, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdWithRoleAsync(employeeId, ct)
            ?? throw new InvalidOperationException($"Empleado {employeeId} no encontrado");
        entity.Documento = dto.Documento.Trim();
        entity.NombreCompleto = dto.NombreCompleto.Trim();
        entity.Area = dto.Area?.Trim() ?? "";
        entity.Proyecto = dto.Proyecto?.Trim() ?? "";
        entity.ProfileCompleted = true;
        await _repository.UpdateAsync(entity, ct);
    }
}
