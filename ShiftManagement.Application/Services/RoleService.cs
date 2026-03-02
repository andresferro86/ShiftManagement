using AutoMapper;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _repository;
    private readonly IMapper _mapper;

    public RoleService(IRoleRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<RoleDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct);
        return entity == null ? null : _mapper.Map<RoleDto>(entity);
    }

    public async Task<IReadOnlyList<RoleDto>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _repository.GetAllAsync(ct);
        return _mapper.Map<IReadOnlyList<RoleDto>>(entities);
    }

    public async Task<RoleDto> CreateAsync(CreateRoleDto dto, CancellationToken ct = default)
    {
        var entity = _mapper.Map<Role>(dto);
        entity.Id = Guid.NewGuid();
        var created = await _repository.AddAsync(entity, ct);
        return _mapper.Map<RoleDto>(created);
    }

    public async Task<RoleDto> UpdateAsync(Guid id, UpdateRoleDto dto, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException($"Cargo {id} no encontrado");
        _mapper.Map(dto, entity);
        await _repository.UpdateAsync(entity, ct);
        return _mapper.Map<RoleDto>(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException($"Cargo {id} no encontrado");
        await _repository.DeleteAsync(entity, ct);
    }
}
