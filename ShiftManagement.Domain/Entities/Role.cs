namespace ShiftManagement.Domain.Entities;

public class Role
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int ShiftDurationHours { get; set; } = 9;
    public TimeSpan NightStartTime { get; set; } = new(21, 0, 0);  // 21:00
    public TimeSpan NightEndTime { get; set; } = new(6, 0, 0);     // 06:00
    public bool AppliesSundayRecargo { get; set; }
    public bool AppliesHolidayRecargo { get; set; }

    /// <summary>Máxima hora de fin de turno (ej: 18:00 para Tech Support Intern). Null = sin límite.</summary>
    public TimeSpan? MaxEndTime { get; set; }
    /// <summary>Si puede trabajar domingos.</summary>
    public bool WorksOnSundays { get; set; } = true;
    /// <summary>Si puede trabajar festivos.</summary>
    public bool WorksOnHolidays { get; set; } = true;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
