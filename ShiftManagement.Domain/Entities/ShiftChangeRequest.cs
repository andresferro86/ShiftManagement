namespace ShiftManagement.Domain.Entities;

public class ShiftChangeRequest
{
    public Guid Id { get; set; }
    public Guid ShiftId { get; set; }
    /// <summary>Empleado que solicita el cambio (tiene el turno actual).</summary>
    public Guid? RequestedByEmployeeId { get; set; }
    /// <summary>Empleado con quien se quiere cambiar (debe confirmar).</summary>
    public Guid? RequestedToEmployeeId { get; set; }
    public string Comment { get; set; } = string.Empty;
    public ChangeRequestStatus Status { get; set; } = ChangeRequestStatus.Pending;
    public DateTime RequestedAt { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public Shift Shift { get; set; } = null!;
    public Employee? RequestedByEmployee { get; set; }
    public Employee? RequestedToEmployee { get; set; }
}

public enum ChangeRequestStatus
{
    Pending,
    Approved,
    Rejected
}
