namespace ShiftManagement.Application.DTOs;

public record SurchargeReportDto(
    string EmployeeNombre,
    string EmployeeDocumento,
    string CargoNombre,
    string Proyecto,
    string Area,
    string Lider,
    List<SurchargeReportRowDto> Rows,
    double TotalHoras,
    double TotalHorasNocturnas,
    double TotalHorasDominicales,
    double TotalHorasDominicalesNocturnas
);

public record SurchargeReportRowDto(
    DateTime Fecha,
    bool EsLunVie,
    bool EsSabado,
    bool EsDomingoOFestivo,
    DateTime? HoraInicioRecargo,
    DateTime? HoraFinRecargo,
    double TotalHorasRecargo,
    string Justificacion,
    string Observaciones
);
