using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Web.Pages.Account;

[Authorize]
public class ChangePasswordRequiredModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChangePasswordRequiredModel(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "La nueva contraseña es requerida")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener entre 6 y 100 caracteres")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Las contraseñas no coinciden")]
        public string ConfirmPassword { get; set; } = "";
    }

    public IActionResult OnGet()
    {
        if (!User.Identity?.IsAuthenticated ?? true)
            return RedirectToPage("/Account/Login");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        if (Input.NewPassword != Input.ConfirmPassword)
        {
            ErrorMessage = "Las contraseñas no coinciden.";
            return Page();
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            ErrorMessage = "Usuario no encontrado.";
            return Page();
        }

        if (!user.RequirePasswordChangeOnNextLogin)
        {
            return LocalRedirect("~/");
        }

        user.RequirePasswordChangeOnNextLogin = false;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            ErrorMessage = string.Join(" ", updateResult.Errors.Select(e => e.Description));
            return Page();
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await _userManager.ResetPasswordAsync(user, token, Input.NewPassword);
        if (!resetResult.Succeeded)
        {
            user.RequirePasswordChangeOnNextLogin = true;
            await _userManager.UpdateAsync(user);
            ErrorMessage = string.Join(" ", resetResult.Errors.Select(e => e.Description));
            return Page();
        }

        await _signInManager.RefreshSignInAsync(user);
        return LocalRedirect("~/");
    }
}
