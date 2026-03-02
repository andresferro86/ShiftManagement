namespace ShiftManagement.Domain.Entities;

public class Shift
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public ShiftSource Source { get; set; } = ShiftSource.Auto;
    public ShiftStatus Status { get; set; } = ShiftStatus.PendingConfirmation;
    public string? ChangeRequestComment { get; set; }

    public Employee Employee { get; set; } = null!;
}

public enum ShiftSource
{
    Auto,
    Manual
}

public enum ShiftStatus
{
    PendingConfirmation,
    Confirmed,
    ChangeRequested
}
