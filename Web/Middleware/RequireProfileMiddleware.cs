using Microsoft.AspNetCore.Identity;
using ShiftManagement.Application.Interfaces;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Web.Middleware;

public class RequireProfileMiddleware
{
    private readonly RequestDelegate _next;

    public RequireProfileMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> userManager, IEmployeeService employeeService)
    {
        var path = context.Request.Path.Value ?? "";
        if (path.Contains("/complete-profile", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Account/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Identity/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/_", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) ||
            path.Contains(".css") || path.Contains(".js") || path.Contains(".ico"))
        {
            await _next(context);
            return;
        }

        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user != null)
            {
                if (user.RequirePasswordChangeOnNextLogin)
                {
                    context.Response.Redirect("/Account/ChangePasswordRequired");
                    return;
                }
                if (user.EmployeeId != null)
                {
                    var emp = await employeeService.GetByIdAsync(user.EmployeeId.Value);
                    if (emp?.ProfileCompleted == false)
                    {
                        context.Response.Redirect("/complete-profile");
                        return;
                    }
                }
            }
        }

        await _next(context);
    }
}
