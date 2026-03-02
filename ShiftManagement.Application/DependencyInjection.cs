using Microsoft.Extensions.DependencyInjection;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Application.Mapping;
using ShiftManagement.Application.Services;

namespace ShiftManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(MappingProfile).Assembly);
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IShiftService, ShiftService>();
        services.AddScoped<IHolidayService, HolidayService>();

        return services;
    }
}
