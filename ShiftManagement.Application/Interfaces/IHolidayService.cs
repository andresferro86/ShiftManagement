using ShiftManagement.Application.DTOs;

namespace ShiftManagement.Application.Interfaces;

public interface IHolidayService
{
    Task<HolidayDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<HolidayDto>> GetAllAsync(CancellationToken ct = default);
    Task<HolidayDto> CreateAsync(CreateHolidayDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Importa los festivos de Colombia para el año indicado. No duplica existentes.</summary>
    Task<int> ImportColombianHolidaysAsync(int year, CancellationToken ct = default);
}
