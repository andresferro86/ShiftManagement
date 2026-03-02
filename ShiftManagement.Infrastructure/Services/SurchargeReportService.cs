using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ShiftManagement.Application.DTOs;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Application.Models;
using ShiftManagement.Domain.Entities;

namespace ShiftManagement.Infrastructure.Services;

public class SurchargeReportService : ISurchargeReportService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IShiftRepository _shiftRepository;
    private readonly ISurchargeCalculator _surchargeCalculator;
    private readonly IHolidayRepository _holidayRepository;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly ILogger<SurchargeReportService> _logger;

    public SurchargeReportService(
        IEmployeeRepository employeeRepository,
        IShiftRepository shiftRepository,
        ISurchargeCalculator surchargeCalculator,
        IHolidayRepository holidayRepository,
        IWebHostEnvironment webHostEnvironment,
        ILogger<SurchargeReportService> logger)
    {
        _employeeRepository = employeeRepository;
        _shiftRepository = shiftRepository;
        _surchargeCalculator = surchargeCalculator;
        _holidayRepository = holidayRepository;
        _webHostEnvironment = webHostEnvironment;
        _logger = logger;
    }

    public async Task<SurchargeReportDto?> GetReportAsync(Guid employeeId, int year, int month, CancellationToken ct = default)
    {
        var employee = await _employeeRepository.GetByIdWithRoleAsync(employeeId, ct);
        if (employee?.Cargo == null) return null;

        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1);
        var shifts = await _shiftRepository.GetByEmployeeAndDateRangeAsync(employeeId, start, end, ct);

        var rows = new List<SurchargeReportRowDto>();
        double totalHoras = 0, totalNocturnas = 0, totalDominicales = 0, totalDomNocturnas = 0;

        foreach (var shift in shifts.OrderBy(s => s.StartDateTime))
        {
            var surcharge = await _surchargeCalculator.CalculateAsync(shift, employee.Cargo, ct);
            var isHoliday = await _holidayRepository.IsHolidayAsync(shift.StartDateTime.Date, ct);
            var dow = shift.StartDateTime.DayOfWeek;

            var horasConRecargo = surcharge.HorasNocturnas + surcharge.HorasDominicales + surcharge.HorasDominicalesNocturnas;

            // Solo aparecen turnos que tengan algún recargo
            if (horasConRecargo <= 0)
                continue;

            totalHoras += (shift.EndDateTime - shift.StartDateTime).TotalHours;
            totalNocturnas += surcharge.HorasNocturnas;
            totalDominicales += surcharge.HorasDominicales;
            totalDomNocturnas += surcharge.HorasDominicalesNocturnas;

            DateTime? horaInicioRecargo = null;
            DateTime? horaFinRecargo = null;
            if (surcharge.SurchargeSegments.Count > 0)
            {
                horaInicioRecargo = surcharge.SurchargeSegments.Min(s => s.Start);
                horaFinRecargo = surcharge.SurchargeSegments.Max(s => s.End);
            }

            rows.Add(new SurchargeReportRowDto(
                shift.StartDateTime,
                dow >= DayOfWeek.Monday && dow <= DayOfWeek.Friday,
                dow == DayOfWeek.Saturday,
                dow == DayOfWeek.Sunday || isHoliday,
                horaInicioRecargo,
                horaFinRecargo,
                horasConRecargo,
                BuildJustification(surcharge, dow, isHoliday),
                ""
            ));
        }

        var liderNombre = await ResolveLiderNombreAsync(employee.Lider ?? "", ct);

        return new SurchargeReportDto(
            employee.NombreCompleto,
            employee.Documento,
            employee.Cargo.Nombre,
            employee.Proyecto ?? "",
            employee.Area ?? "",
            liderNombre,
            rows,
            totalHoras,
            totalNocturnas,
            totalDominicales,
            totalDomNocturnas
        );
    }

    public async Task<byte[]> GeneratePdfAsync(Guid employeeId, int year, int month, bool includeSignature = false, CancellationToken ct = default)
    {
        var report = await GetReportAsync(employeeId, year, month, ct);
        if (report == null) return Array.Empty<byte>();

        byte[]? signatureImage = null;
        if (includeSignature)
            signatureImage = await _employeeRepository.GetSignatureAsync(employeeId, ct);

        QuestPDF.Settings.License = LicenseType.Community;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(9).FontColor(Colors.Grey.Darken3));

                page.Header().Element(c => ComposeHeader(c, report, GetLogoPath()));
                page.Content().Element(c => ComposeContent(c, report, signatureImage));
                page.Footer().Element(ComposeFooter);
            });
        });

        return doc.GeneratePdf();
    }

    private string GetLogoPath()
    {
        var path = Path.Combine(_webHostEnvironment.WebRootPath ?? "", "images", "MO-Logo_Primary_Color.svg");
        return File.Exists(path) ? path : "";
    }

    private static void ComposeHeader(IContainer container, SurchargeReportDto report, string logoPath)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(c =>
                {
                    if (!string.IsNullOrEmpty(logoPath))
                    {
                        try
                        {
                            var logo = SvgImage.FromFile(logoPath);
                            c.Item().Width(140).Svg(logo).FitWidth();
                        }
                        catch
                        {
                            c.Item().Text("MO Credit Platform").Bold().FontSize(14).FontColor("#FC6337");
                        }
                    }
                    else
                    {
                        c.Item().Text("MO Credit Platform").Bold().FontSize(14).FontColor("#FC6337");
                    }
                    c.Item().Text("REPORTE HORAS SUPLEMENTARIAS").Bold().FontSize(16).FontColor("#2A2C2F");
                });
                row.RelativeItem().AlignRight().Column(c =>
                {
                    c.Item().Text("MO TECNOLOGIAS COLOMBIA SAS");
                    c.Item().Text("NIT: 901.038.343-4");
                });
            });
            column.Item().Height(20);
            column.Item().Row(row =>
            {
                row.RelativeItem().Text($"NOMBRE: {report.EmployeeNombre}");
                row.RelativeItem().Text($"CC N°: {report.EmployeeDocumento}");
                row.RelativeItem().Text($"CARGO: {report.CargoNombre}");
            });
            column.Item().Row(row =>
            {
                row.RelativeItem().Text($"PROYECTO: {report.Proyecto}");
                row.RelativeItem().Text($"ÁREA: {report.Area}");
                row.RelativeItem().Text($"LÍDER: {report.Lider}");
            });
        });
    }

    private static void ComposeContent(IContainer container, SurchargeReportDto report, byte[]? signatureImage)
    {
        container.Column(column =>
        {
            column.Item().PaddingTop(15).Text("DETALLE").Bold().FontSize(11);
            column.Item().PaddingTop(8).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(55);
                    columns.ConstantColumn(40);
                    columns.ConstantColumn(40);
                    columns.ConstantColumn(55);
                    columns.ConstantColumn(55);
                    columns.ConstantColumn(40);
                    columns.ConstantColumn(85);
                    columns.RelativeColumn();
                });

                table.Header(header =>
                {
                    header.Cell().Element(CellStyle).AlignCenter().Text("FECHA (dd/mm/aa)");
                    header.Cell().Element(CellStyle).AlignCenter().Text("LUN-SAB");
                    header.Cell().Element(CellStyle).AlignCenter().Text("DOM O FEST");
                    header.Cell().Element(CellStyle).AlignCenter().Text("HORA INICIO");
                    header.Cell().Element(CellStyle).AlignCenter().Text("HORA FIN");
                    header.Cell().Element(CellStyle).AlignCenter().Text("TOTAL HORAS");
                    header.Cell().Element(CellStyle).AlignCenter().Text("JUSTIFICACIÓN");
                    header.Cell().Element(CellStyle).AlignCenter().Text("OBSERVACIONES");
                });

                foreach (var row in report.Rows)
                {
                    table.Cell().Element(CellStyle).Text(row.Fecha.ToString("dd/MM/yy"));
                    table.Cell().Element(CellStyle).AlignCenter().Text(row.EsLunVie || row.EsSabado ? "X" : "");
                    table.Cell().Element(CellStyle).AlignCenter().Text(row.EsDomingoOFestivo ? "X" : "");
                    table.Cell().Element(CellStyle).Text(row.HoraInicioRecargo?.ToString("HH:mm") ?? "-");
                    table.Cell().Element(CellStyle).Text(row.HoraFinRecargo?.ToString("HH:mm") ?? "-");
                    table.Cell().Element(CellStyle).AlignCenter().Text(row.TotalHorasRecargo.ToString("0.#"));
                    table.Cell().Element(CellStyle).Text(row.Justificacion);
                    table.Cell().Element(CellStyle).Text(row.Observaciones);
                }
            });

            column.Item().PaddingTop(100).PaddingHorizontal(80).Row(signRow =>
            {
                const float signatureAreaHeight = 65f;
                signRow.RelativeItem().AlignCenter().Column(c =>
                {
                    c.Item().Width(150).BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(4).Column(inner =>
                    {
                        if (signatureImage != null && signatureImage.Length > 0)
                        {
                            try
                            {
                                inner.Item().Height(60).Width(150).AlignBottom().PaddingBottom(2)
                                    .Image(signatureImage).FitArea();
                            }
                            catch
                            {
                                inner.Item().Height(60).Width(150);
                            }
                        }
                        else
                        {
                            inner.Item().Height(60).Width(150);
                        }
                    });
                    c.Item().PaddingTop(6).AlignCenter().Text("FIRMA TRABAJADOR").FontSize(8);
                });
                signRow.RelativeItem().AlignCenter().Column(c =>
                {
                    c.Item().Height(signatureAreaHeight);
                    c.Item().Width(150).BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingBottom(4);
                    c.Item().PaddingTop(6).AlignCenter().Text("FIRMA: LÍDER").FontSize(8);
                });
            });
        });
    }

    private static void ComposeFooter(IContainer container)
    {
        container.AlignCenter().Text(x => x.Span(" "));
    }

    private static IContainer CellStyle(IContainer c) =>
        c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).PaddingHorizontal(2);

    private async Task<string> ResolveLiderNombreAsync(string lider, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(lider)) return "";
        if (!lider.Contains('@')) return lider;
        var leaderEmp = await _employeeRepository.GetByEmailAsync(lider.Trim(), ct);
        return leaderEmp?.NombreCompleto ?? lider;
    }

    private static string BuildJustification(SurchargeResult s, DayOfWeek dow, bool isHoliday)
    {
        if (s.HorasDominicalesNocturnas > 0) return "nocturno dominical";
        if (s.HorasDominicales > 0) return "Turno soporte";
        if (s.HorasNocturnas > 0 && dow >= DayOfWeek.Monday && dow <= DayOfWeek.Saturday && !isHoliday)
            return "Recargo nocturno";
        return "Turno soporte";
    }
}
