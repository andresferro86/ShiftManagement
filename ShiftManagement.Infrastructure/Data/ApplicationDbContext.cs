using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShiftManagement.Domain.Entities;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Role> Cargos => Set<Role>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<ShiftChangeRequest> ShiftChangeRequests => Set<ShiftChangeRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Role>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            e.Property(x => x.NightStartTime).HasConversion(
                v => v.Ticks,
                v => TimeSpan.FromTicks(v));
            e.Property(x => x.NightEndTime).HasConversion(
                v => v.Ticks,
                v => TimeSpan.FromTicks(v));
            e.Property(x => x.MaxEndTime).HasConversion(
                v => v.HasValue ? v.Value.Ticks : (long?)null,
                v => v.HasValue ? TimeSpan.FromTicks(v.Value) : null);
        });

        builder.Entity<Employee>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Documento).HasMaxLength(50).IsRequired();
            e.Property(x => x.NombreCompleto).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(256).IsRequired();
            e.Property(x => x.Area).HasMaxLength(100);
            e.Property(x => x.Proyecto).HasMaxLength(100);
            e.Property(x => x.Lider).HasMaxLength(200);
            e.HasOne(x => x.Cargo).WithMany(r => r.Employees).HasForeignKey(x => x.CargoId);
        });

        builder.Entity<Shift>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ChangeRequestComment).HasMaxLength(500);
            e.HasOne(x => x.Employee).WithMany(emp => emp.Shifts).HasForeignKey(x => x.EmployeeId);
        });

        builder.Entity<Holiday>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Description).HasMaxLength(200);
        });

        builder.Entity<ShiftChangeRequest>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Comment).HasMaxLength(500);
            e.HasOne(x => x.Shift).WithMany().HasForeignKey(x => x.ShiftId);
            e.HasOne(x => x.RequestedByEmployee).WithMany().HasForeignKey(x => x.RequestedByEmployeeId).IsRequired(false);
            e.HasOne(x => x.RequestedToEmployee).WithMany().HasForeignKey(x => x.RequestedToEmployeeId).IsRequired(false);
        });
    }
}
