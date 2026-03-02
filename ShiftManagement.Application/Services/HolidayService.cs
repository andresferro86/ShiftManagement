using AutoMapper;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Services;

public class HolidayService : IHolidayService
{
    private readonly IHolidayRepository _repository;
    private readonly IMapper _mapper;

    public HolidayService(IHolidayRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<HolidayDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct);
        return entity == null ? null : _mapper.Map<HolidayDto>(entity);
    }

    public async Task<IReadOnlyList<HolidayDto>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _repository.GetAllAsync(ct);
        return _mapper.Map<IReadOnlyList<HolidayDto>>(entities);
    }

    public async Task<HolidayDto> CreateAsync(CreateHolidayDto dto, CancellationToken ct = default)
    {
        var entity = _mapper.Map<Holiday>(dto);
        entity.Id = Guid.NewGuid();
        var created = await _repository.AddAsync(entity, ct);
        return _mapper.Map<HolidayDto>(created);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException($"Festivo {id} no encontrado");
        await _repository.DeleteAsync(entity, ct);
    }

    public async Task<int> ImportColombianHolidaysAsync(int year, CancellationToken ct = default)
    {
        var holidays = ColombianHolidaysProvider.GetHolidaysForYear(year);
        var existing = await _repository.GetHolidaysInRangeAsync(
            new DateTime(year, 1, 1),
            new DateTime(year, 12, 31), ct);
        var existingDates = existing.Select(h => h.Date.Date).ToHashSet();
        var added = 0;
        foreach (var (date, desc) in holidays)
        {
            if (existingDates.Contains(date.Date)) continue;
            await CreateAsync(new CreateHolidayDto(date, desc), ct);
            existingDates.Add(date.Date);
            added++;
        }
        return added;
    }
}
