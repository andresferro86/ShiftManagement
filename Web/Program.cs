using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShiftManagement.Application;
using ShiftManagement.Infrastructure;
using ShiftManagement.Infrastructure.Data;
using ShiftManagement.Web.Middleware;

// PostgreSQL: permitir DateTime Local (Npgsql 6+ requiere UTC por defecto)
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddRazorPages();
builder.Services.AddControllers();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    options.SlidingExpiration = true;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShiftManagement.Infrastructure.Data.ApplicationDbContext>();
    await db.Database.MigrateAsync();

    // Agregar columnas RequestedByEmployeeId y RequestedToEmployeeId si no existen (para solicitudes de cambio entre compañeros)
    try
    {
        await db.Database.ExecuteSqlRawAsync(@"ALTER TABLE ""ShiftChangeRequests"" ADD COLUMN IF NOT EXISTS ""RequestedByEmployeeId"" uuid NULL");
        await db.Database.ExecuteSqlRawAsync(@"ALTER TABLE ""ShiftChangeRequests"" ADD COLUMN IF NOT EXISTS ""RequestedToEmployeeId"" uuid NULL");
        await db.Database.ExecuteSqlRawAsync(@"CREATE INDEX IF NOT EXISTS ""IX_ShiftChangeRequests_RequestedByEmployeeId"" ON ""ShiftChangeRequests"" (""RequestedByEmployeeId"")");
        await db.Database.ExecuteSqlRawAsync(@"CREATE INDEX IF NOT EXISTS ""IX_ShiftChangeRequests_RequestedToEmployeeId"" ON ""ShiftChangeRequests"" (""RequestedToEmployeeId"")");
    }
    catch { /* Ignorar si ya existen */ }

    // Renombrar Tech Support 1 (Sena) a Tech Support Intern si existe
    var oldSena = await db.Cargos.FirstOrDefaultAsync(r => r.Nombre == "Tech Support 1 (Sena)");
    if (oldSena != null)
    {
        oldSena.Nombre = "Tech Support Intern";
        await db.SaveChangesAsync();
    }

    // Seed cargos (roles de turnos) para Tech Support
    var cargos = new[]
    {
        (Nombre: "Tech Support 3", MaxEnd: (TimeSpan?)null, Sun: true, Hol: true),
        (Nombre: "Tech Support 2", MaxEnd: (TimeSpan?)null, Sun: true, Hol: true),
        (Nombre: "Tech Support 1", MaxEnd: (TimeSpan?)null, Sun: true, Hol: true),
        (Nombre: "Tech Support Intern", MaxEnd: TimeSpan.FromHours(18), Sun: false, Hol: false)
    };
    foreach (var c in cargos)
    {
        if (!await db.Cargos.AnyAsync(r => r.Nombre == c.Nombre))
        {
            db.Cargos.Add(new ShiftManagement.Domain.Entities.Role
            {
                Id = Guid.NewGuid(),
                Nombre = c.Nombre,
                ShiftDurationHours = 8,
                NightStartTime = TimeSpan.FromHours(21),
                NightEndTime = TimeSpan.FromHours(6),
                AppliesSundayRecargo = true,
                AppliesHolidayRecargo = true,
                MaxEndTime = c.MaxEnd,
                WorksOnSundays = c.Sun,
                WorksOnHolidays = c.Hol
            });
        }
    }
    await db.SaveChangesAsync();

    // Importar festivos Colombia (años actual y siguiente)
    var holidayService = scope.ServiceProvider.GetRequiredService<ShiftManagement.Application.Interfaces.IHolidayService>();
    var year = DateTime.Today.Year;
    await holidayService.ImportColombianHolidaysAsync(year);
    await holidayService.ImportColombianHolidaysAsync(year + 1);

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var roles = new[] { "Admin", "Empleado", "Tech Support 1", "Tech Support 2", "Tech Support 3", "Tech Support Intern" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Migrar usuarios de "Tech Support 1 (Sena)" a "Tech Support Intern"
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var usersWithOldRole = await userManager.GetUsersInRoleAsync("Tech Support 1 (Sena)");
    if (usersWithOldRole.Count > 0)
    {
        foreach (var user in usersWithOldRole)
        {
            await userManager.RemoveFromRoleAsync(user, "Tech Support 1 (Sena)");
            await userManager.AddToRoleAsync(user, "Tech Support Intern");
        }
    }

    // Crear o actualizar usuarios Admin
    
    // Usuario principal
    const string adminEmail = "andres.ferro@wearemo.com";
    const string adminPassword = "Ferro2025..";
    
    // Usuario de prueba: User 1 / Password1!
    const string testEmail = "user1@test.com";
    const string testPassword = "Password1!";
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(adminUser, adminPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
        else
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"No se pudo crear el usuario Admin: {errors}");
        }
    }
    else
    {
        var token = await userManager.GeneratePasswordResetTokenAsync(adminUser);
        await userManager.ResetPasswordAsync(adminUser, token, adminPassword);
    }

    // Usuario de prueba: user1@test.com / User11!
    var testUser = await userManager.FindByEmailAsync(testEmail);
    if (testUser == null)
    {
        testUser = new ApplicationUser
        {
            UserName = testEmail,
            Email = testEmail,
            EmailConfirmed = true
        };
        var testResult = await userManager.CreateAsync(testUser, testPassword);
        if (testResult.Succeeded)
            await userManager.AddToRoleAsync(testUser, "Admin");
    }
    else
    {
        var token = await userManager.GeneratePasswordResetTokenAsync(testUser);
        await userManager.ResetPasswordAsync(testUser, token, testPassword);
    }

    // Seed empleados Tech Support (crear o actualizar con nombre y cargo según lista)
    var employeesToSeed = new[]
    {
        (Nombre: "Jorge Lizcano", Email: "jorge.lizcano@wearemo.com", Cargo: "Tech Support 3"),
        (Nombre: "Fernanda Leon", Email: "fernanda.leon@wearemo.com", Cargo: "Tech Support 3"),
        (Nombre: "Richard Vivas", Email: "Richard.vivas@wearemo.com", Cargo: "Tech Support 2"),
        (Nombre: "Diana Umaña", Email: "diana.umana@wearemo.com", Cargo: "Tech Support 2"),
        (Nombre: "Maicol Ruiz", Email: "Maicol.ruiz@wearemo.com", Cargo: "Tech Support 1"),
        (Nombre: "Erika Tellez", Email: "erika.tellez@wearemo.com", Cargo: "Tech Support 1"),
        (Nombre: "Jorge Bran", Email: "jorge.bran@wearemo.com", Cargo: "Tech Support 1"),
        (Nombre: "Anyi Susano", Email: "angie.susano@wearemo.com", Cargo: "Tech Support Intern"),
        (Nombre: "Carlos Alvarez", Email: "carlos.alvarez@wearemo.com", Cargo: "Tech Support Intern"),
        (Nombre: "Sergio Moya", Email: "sergio.moya@wearemo.com", Cargo: "Tech Support Intern"),
        (Nombre: "Cristian Castillo", Email: "cristian.castillo@wearemo.com", Cargo: "Tech Support Intern"),
    };
    const string defaultEmployeePassword = "Wearemo2025!";
    const string defaultLider = "andres.ferro@wearemo.com";

    var cargosList = await db.Cargos.ToListAsync();
    foreach (var (nombre, email, cargoNombre) in employeesToSeed)
    {
        var cargo = cargosList.FirstOrDefault(c => c.Nombre == cargoNombre);
        if (cargo == null) continue;

        var emailNorm = email.Trim().ToLowerInvariant();
        var emp = await db.Employees.FirstOrDefaultAsync(e => e.Email.ToLower() == emailNorm);
        if (emp == null)
        {
            emp = new ShiftManagement.Domain.Entities.Employee
            {
                Id = Guid.NewGuid(),
                Documento = "",
                NombreCompleto = nombre,
                Email = email.Trim(),
                CargoId = cargo.Id,
                Activo = true,
                Lider = defaultLider,
                ProfileCompleted = true
            };
            db.Employees.Add(emp);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(emp.NombreCompleto)) emp.NombreCompleto = nombre;
            emp.CargoId = cargo.Id;
            emp.Activo = true;
        }
    }
    await db.SaveChangesAsync();

    foreach (var (nombre, email, cargoNombre) in employeesToSeed)
    {
        var emp = await db.Employees.FirstOrDefaultAsync(e => e.Email.ToLower() == email.Trim().ToLowerInvariant());
        if (emp == null) continue;

        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email.Trim(),
                Email = email.Trim(),
                Nombre = nombre,
                EmployeeId = emp.Id,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, defaultEmployeePassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(user, cargoNombre);
        }
        else
        {
            user.EmployeeId = emp.Id;
            user.Nombre = nombre;
            user.Email = email.Trim();
            user.UserName = email.Trim();
            await userManager.UpdateAsync(user);
            var currentRoles = await userManager.GetRolesAsync(user);
            if (!currentRoles.Contains(cargoNombre))
            {
                await userManager.RemoveFromRolesAsync(user, currentRoles);
                await userManager.AddToRoleAsync(user, cargoNombre);
            }
        }
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<RequireProfileMiddleware>();

app.UseAntiforgery();

app.MapRazorPages();
app.MapControllers();
app.MapRazorComponents<ShiftManagement.Web.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();
