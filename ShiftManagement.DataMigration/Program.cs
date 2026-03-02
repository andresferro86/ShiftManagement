using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ShiftManagement.Domain.Entities;
using ShiftManagement.Infrastructure.Data;

// PostgreSQL: permitir DateTime Local al leer
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// Cargar configuración (buscar appsettings.json junto al ejecutable)
var basePath = AppContext.BaseDirectory;
var config = new ConfigurationBuilder()
    .SetBasePath(basePath)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var pgConn = config["PostgresConnection"];
var sqlConn = config["SqlServerConnection"];

if (string.IsNullOrEmpty(pgConn) || string.IsNullOrEmpty(sqlConn))
{
    Console.WriteLine("ERROR: Configura PostgresConnection y SqlServerConnection en appsettings.json");
    return 1;
}

if (sqlConn.Contains("TU_CONTRASEÑA"))
{
    Console.WriteLine("ERROR: Reemplaza TU_CONTRASEÑA en appsettings.json por la contraseña real de SQL Server");
    return 1;
}

var clearFirst = args.Contains("--clear");
if (clearFirst)
    Console.WriteLine("Modo: Limpiar SQL Server primero y luego migrar.\n");
else
    Console.WriteLine("Modo: Migrar solo registros nuevos (omitir existentes). Usa --clear para vaciar SQL Server antes.\n");

Console.WriteLine("=== Migración de datos PostgreSQL -> SQL Server ===\n");

// Configurar DbContext para PostgreSQL (origen)
var pgOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseNpgsql(pgConn)
    .Options;

// Configurar DbContext para SQL Server (destino)
var sqlOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer(sqlConn)
    .Options;

using var pgDb = new ApplicationDbContext(pgOptions);
using var sqlDb = new ApplicationDbContext(sqlOptions);

try
{
    if (clearFirst)
    {
        Console.WriteLine("Limpiando datos existentes en SQL Server...");
        sqlDb.ShiftChangeRequests.RemoveRange(await sqlDb.ShiftChangeRequests.ToListAsync());
        sqlDb.Shifts.RemoveRange(await sqlDb.Shifts.ToListAsync());
        sqlDb.UserTokens.RemoveRange(await sqlDb.UserTokens.ToListAsync());
        sqlDb.UserLogins.RemoveRange(await sqlDb.UserLogins.ToListAsync());
        sqlDb.UserClaims.RemoveRange(await sqlDb.UserClaims.ToListAsync());
        sqlDb.UserRoles.RemoveRange(await sqlDb.UserRoles.ToListAsync());
        sqlDb.RoleClaims.RemoveRange(await sqlDb.RoleClaims.ToListAsync());
        sqlDb.Users.RemoveRange(await sqlDb.Users.ToListAsync());
        sqlDb.Roles.RemoveRange(await sqlDb.Roles.ToListAsync());
        sqlDb.Employees.RemoveRange(await sqlDb.Employees.ToListAsync());
        sqlDb.Holidays.RemoveRange(await sqlDb.Holidays.ToListAsync());
        sqlDb.Cargos.RemoveRange(await sqlDb.Cargos.ToListAsync());
        await sqlDb.SaveChangesAsync();
        Console.WriteLine("  -> Limpieza completada.\n");
    }

    // 1. Cargos (Roles)
    Console.WriteLine("Migrando Cargos...");
    var cargos = await pgDb.Cargos.AsNoTracking().ToListAsync();
    foreach (var c in cargos)
    {
        if (!await sqlDb.Cargos.AnyAsync(x => x.Id == c.Id))
        {
            sqlDb.Cargos.Add(new Role
            {
                Id = c.Id,
                Nombre = c.Nombre,
                ShiftDurationHours = c.ShiftDurationHours,
                NightStartTime = c.NightStartTime,
                NightEndTime = c.NightEndTime,
                AppliesSundayRecargo = c.AppliesSundayRecargo,
                AppliesHolidayRecargo = c.AppliesHolidayRecargo,
                MaxEndTime = c.MaxEndTime,
                WorksOnSundays = c.WorksOnSundays,
                WorksOnHolidays = c.WorksOnHolidays
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {cargos.Count} cargos migrados.\n");

    // 2. Holidays
    Console.WriteLine("Migrando Holidays...");
    var holidays = await pgDb.Holidays.AsNoTracking().ToListAsync();
    foreach (var h in holidays)
    {
        if (!await sqlDb.Holidays.AnyAsync(x => x.Id == h.Id))
        {
            sqlDb.Holidays.Add(new Holiday
            {
                Id = h.Id,
                Date = h.Date,
                Description = h.Description
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {holidays.Count} festivos migrados.\n");

    // 3. Employees
    Console.WriteLine("Migrando Employees...");
    var employees = await pgDb.Employees.AsNoTracking().ToListAsync();
    foreach (var e in employees)
    {
        if (!await sqlDb.Employees.AnyAsync(x => x.Id == e.Id))
        {
            sqlDb.Employees.Add(new Employee
            {
                Id = e.Id,
                Documento = e.Documento ?? "",
                NombreCompleto = e.NombreCompleto,
                Email = e.Email,
                CargoId = e.CargoId,
                Area = e.Area ?? "",
                Proyecto = e.Proyecto ?? "",
                Lider = e.Lider ?? "",
                Activo = e.Activo,
                ProfileCompleted = e.ProfileCompleted,
                SignatureImage = e.SignatureImage
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {employees.Count} empleados migrados.\n");

    // 4. AspNetRoles
    Console.WriteLine("Migrando AspNetRoles...");
    var roles = await pgDb.Roles.AsNoTracking().ToListAsync();
    foreach (var r in roles)
    {
        if (!await sqlDb.Roles.AnyAsync(x => x.Id == r.Id))
        {
            sqlDb.Roles.Add(new Microsoft.AspNetCore.Identity.IdentityRole
            {
                Id = r.Id,
                Name = r.Name,
                NormalizedName = r.NormalizedName,
                ConcurrencyStamp = r.ConcurrencyStamp
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {roles.Count} roles de Identity migrados.\n");

    // 5. AspNetUsers
    Console.WriteLine("Migrando AspNetUsers...");
    var users = await pgDb.Users.AsNoTracking().ToListAsync();
    foreach (var u in users)
    {
        if (!await sqlDb.Users.AnyAsync(x => x.Id == u.Id))
        {
            sqlDb.Users.Add(new ApplicationUser
            {
                Id = u.Id,
                UserName = u.UserName,
                NormalizedUserName = u.NormalizedUserName,
                Email = u.Email,
                NormalizedEmail = u.NormalizedEmail,
                EmailConfirmed = u.EmailConfirmed,
                PasswordHash = u.PasswordHash,
                SecurityStamp = u.SecurityStamp,
                ConcurrencyStamp = u.ConcurrencyStamp,
                PhoneNumber = u.PhoneNumber,
                PhoneNumberConfirmed = u.PhoneNumberConfirmed,
                TwoFactorEnabled = u.TwoFactorEnabled,
                LockoutEnd = u.LockoutEnd,
                LockoutEnabled = u.LockoutEnabled,
                AccessFailedCount = u.AccessFailedCount,
                Nombre = u.Nombre,
                EmployeeId = u.EmployeeId,
                RequirePasswordChangeOnNextLogin = u.RequirePasswordChangeOnNextLogin
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {users.Count} usuarios migrados.\n");

    // 6. Shifts
    Console.WriteLine("Migrando Shifts...");
    var shifts = await pgDb.Shifts.AsNoTracking().ToListAsync();
    foreach (var s in shifts)
    {
        if (!await sqlDb.Shifts.AnyAsync(x => x.Id == s.Id))
        {
            sqlDb.Shifts.Add(new Shift
            {
                Id = s.Id,
                EmployeeId = s.EmployeeId,
                StartDateTime = s.StartDateTime,
                EndDateTime = s.EndDateTime,
                Source = s.Source,
                Status = s.Status,
                ChangeRequestComment = s.ChangeRequestComment ?? ""
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {shifts.Count} turnos migrados.\n");

    // 7. ShiftChangeRequests
    Console.WriteLine("Migrando ShiftChangeRequests...");
    var changeRequests = await pgDb.ShiftChangeRequests.AsNoTracking().ToListAsync();
    foreach (var cr in changeRequests)
    {
        if (!await sqlDb.ShiftChangeRequests.AnyAsync(x => x.Id == cr.Id))
        {
            sqlDb.ShiftChangeRequests.Add(new ShiftChangeRequest
            {
                Id = cr.Id,
                ShiftId = cr.ShiftId,
                RequestedByEmployeeId = cr.RequestedByEmployeeId,
                RequestedToEmployeeId = cr.RequestedToEmployeeId,
                Comment = cr.Comment ?? "",
                Status = cr.Status,
                RequestedAt = cr.RequestedAt,
                ReviewedBy = cr.ReviewedBy,
                ReviewedAt = cr.ReviewedAt
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {changeRequests.Count} solicitudes de cambio migradas.\n");

    // 8. AspNetUserRoles
    Console.WriteLine("Migrando AspNetUserRoles...");
    var userRoles = await pgDb.UserRoles.AsNoTracking().ToListAsync();
    foreach (var ur in userRoles)
    {
        if (!await sqlDb.UserRoles.AnyAsync(x => x.UserId == ur.UserId && x.RoleId == ur.RoleId))
        {
            sqlDb.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string>
            {
                UserId = ur.UserId,
                RoleId = ur.RoleId
            });
        }
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> {userRoles.Count} asignaciones usuario-rol migradas.\n");

    // 9. AspNetUserClaims, AspNetUserLogins, AspNetUserTokens, AspNetRoleClaims (si existen)
    Console.WriteLine("Migrando tablas adicionales de Identity...");
    var userClaims = await pgDb.UserClaims.AsNoTracking().ToListAsync();
    foreach (var uc in userClaims)
    {
        if (!await sqlDb.UserClaims.AnyAsync(x => x.Id == uc.Id))
            sqlDb.UserClaims.Add(uc);
    }
    var userLogins = await pgDb.UserLogins.AsNoTracking().ToListAsync();
    foreach (var ul in userLogins)
    {
        if (!await sqlDb.UserLogins.AnyAsync(x => x.LoginProvider == ul.LoginProvider && x.ProviderKey == ul.ProviderKey && x.UserId == ul.UserId))
            sqlDb.UserLogins.Add(ul);
    }
    var userTokens = await pgDb.UserTokens.AsNoTracking().ToListAsync();
    foreach (var ut in userTokens)
    {
        if (!await sqlDb.UserTokens.AnyAsync(x => x.UserId == ut.UserId && x.LoginProvider == ut.LoginProvider && x.Name == ut.Name))
            sqlDb.UserTokens.Add(ut);
    }
    var roleClaims = await pgDb.RoleClaims.AsNoTracking().ToListAsync();
    foreach (var rc in roleClaims)
    {
        if (!await sqlDb.RoleClaims.AnyAsync(x => x.Id == rc.Id))
            sqlDb.RoleClaims.Add(rc);
    }
    await sqlDb.SaveChangesAsync();
    Console.WriteLine($"  -> UserClaims: {userClaims.Count}, UserLogins: {userLogins.Count}, UserTokens: {userTokens.Count}, RoleClaims: {roleClaims.Count}\n");

    Console.WriteLine("=== Migración completada correctamente ===");
}
catch (Exception ex)
{
    Console.WriteLine($"\nERROR: {ex.Message}");
    Console.WriteLine(ex.StackTrace);
    return 1;
}

return 0;
