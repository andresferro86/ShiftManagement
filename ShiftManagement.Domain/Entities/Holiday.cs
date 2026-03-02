namespace ShiftManagement.Domain.Entities;

public class Holiday
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
}
