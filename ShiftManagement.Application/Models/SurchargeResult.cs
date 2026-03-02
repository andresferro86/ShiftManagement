namespace ShiftManagement.Application.Models;

public class SurchargeResult
{
    public double HorasDiurnas { get; set; }
    public double HorasNocturnas { get; set; }
    public double HorasDominicales { get; set; }
    public double HorasDominicalesNocturnas { get; set; }
    /// <summary>Segmentos con recargo (inicio, fin) para mostrar hora inicio/fin del recargo.</summary>
    public List<(DateTime Start, DateTime End)> SurchargeSegments { get; set; } = new();
}
