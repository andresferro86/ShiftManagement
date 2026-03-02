namespace ShiftManagement.Application.Interfaces;

public interface IPayrollExcelService
{
    /// <summary>
    /// Genera el reporte Excel de horas suplementarias para un empleado en un periodo.
    /// Usa la plantilla "Reporte Horas Suplementarias.xlsx"
    /// </summary>
    Task<byte[]> GenerateReportAsync(Guid employeeId, DateTime startDate, DateTime endDate, CancellationToken ct = default);
}
