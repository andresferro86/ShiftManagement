using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Application.Services;
using ShiftManagement.Infrastructure.Data;
using ShiftManagement.Infrastructure.Repositories;
using ShiftManagement.Infrastructure.Services;

namespace ShiftManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Database=ShiftManagement;Username=postgres;Password=postgres";

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 6;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IShiftRepository, ShiftRepository>();
        services.AddScoped<IShiftChangeRequestRepository, ShiftChangeRequestRepository>();
        services.AddScoped<IHolidayRepository, HolidayRepository>();
        services.AddScoped<ISurchargeCalculator, SurchargeCalculator>();
        services.AddScoped<IPayrollExcelService, PayrollExcelService>();
        services.AddScoped<ISurchargeReportService, SurchargeReportService>();

        return services;
    }
}
