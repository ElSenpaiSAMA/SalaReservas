using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using salasReservas.Domain.Entities;

namespace salasReservas.Web.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<User> _signInManager;
        private readonly UserManager<User> _userManager;

        public LoginModel(SignInManager<User> signInManager, UserManager<User> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [BindProperty]
        public LoginInput Input { get; set; } = new();

        public string? Error { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            try
            {
                var user = await _userManager.FindByEmailAsync(Input.Email);
                
                if (user == null)
                {
                    Error = "Email o contraseña incorrectos.";
                    return Page();
                }

                var result = await _signInManager.PasswordSignInAsync(
                    user.UserName ?? user.Email!, 
                    Input.Password, 
                    Input.RememberMe, 
                    lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    return RedirectToPage("/Index");
                }
                else if (result.IsLockedOut)
                {
                    Error = "Tu cuenta ha sido bloqueada temporalmente. Intenta más tarde.";
                }
                else if (result.RequiresTwoFactor)
                {
                    Error = "Se requiere autenticación de dos factores.";
                }
                else
                {
                    Error = "Email o contraseña incorrectos.";
                }
            }
            catch (Exception ex)
            {
                Error = $"Error: {ex.Message}";
            }

            return Page();
        }

        public class LoginInput
        {
            [Required(ErrorMessage = "El email es obligatorio")]
            [EmailAddress(ErrorMessage = "Debe ser un formato válido de correo")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "La contraseña es obligatoria")]
            public string Password { get; set; } = string.Empty;

            public bool RememberMe { get; set; } = false;
        }
    }
}