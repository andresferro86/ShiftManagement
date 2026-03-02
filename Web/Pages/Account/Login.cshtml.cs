using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShiftManagement.Infrastructure.Data;

namespace ShiftManagement.Web.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public LoginModel(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "El email es requerido")]
        [EmailAddress]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "La contraseña es requerida")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    public IActionResult OnGet()
    {
        if (_signInManager.IsSignedIn(User))
            return LocalRedirect("~/");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var email = Input.Email?.Trim() ?? "";
        if (string.IsNullOrEmpty(email))
        {
            ErrorMessage = "Ingrese el email.";
            return Page();
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            ErrorMessage = "Email o contraseña incorrectos.";
            return Page();
        }

        var userName = user.UserName ?? user.Email ?? email;
        var result = await _signInManager.PasswordSignInAsync(userName, Input.Password, false, false);

        if (result.Succeeded)
            return LocalRedirect("~/");

        ErrorMessage = "Email o contraseña incorrectos.";
        return Page();
    }
}
