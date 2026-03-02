using ShiftManagement.Application.DTOs;

namespace ShiftManagement.Application.Interfaces;

public interface ISurchargeReportService
{
    Task<SurchargeReportDto?> GetReportAsync(Guid employeeId, int year, int month, CancellationToken ct = default);
    Task<byte[]> GeneratePdfAsync(Guid employeeId, int year, int month, bool includeSignature = false, CancellationToken ct = default);
}
