using ShiftManagement.Application.Models;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Application.Interfaces;

public interface ISurchargeCalculator
{
    /// <summary>
    /// Calcula los recargos de un turno dividiéndolo en segmentos según cruce de medianoche,
    /// horario nocturno, domingos y festivos.
    /// </summary>
    Task<SurchargeResult> CalculateAsync(Shift shift, Role role, CancellationToken ct = default);
    
    /// <summary>
    /// Calcula recargos para un rango de fechas/horas dado un cargo.
    /// </summary>
    Task<SurchargeResult> CalculateAsync(DateTime start, DateTime end, Role role, CancellationToken ct = default);
}
