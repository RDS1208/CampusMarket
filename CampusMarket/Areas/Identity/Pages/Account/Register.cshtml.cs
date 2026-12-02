// Adapted from the ASP.NET Core Identity scaffold, licensed under the MIT license by the .NET Foundation.
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace CampusMarket.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    ApplicationDbContext db,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    IEmailSender emailSender) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; private set; }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        OnGet(returnUrl);
        if (!ModelState.IsValid)
            return Page();

        var user = new ApplicationUser { UserName = Input.Email, Email = Input.Email };

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var result = await users.CreateAsync(user, Input.Password);
            if (result.Succeeded)
                result = await users.AddToRoleAsync(user, RoleNames.User);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return Page();
            }

            await transaction.CommitAsync();
        }

        var code = await users.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUrl = Url.Page("/Account/ConfirmEmail", null,
            new { area = "Identity", userId = user.Id, code, returnUrl = ReturnUrl }, Request.Scheme)!;
        await emailSender.SendEmailAsync(Input.Email, "Confirmă adresa de email",
            $"Pentru a confirma contul, <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>accesează acest link</a>.");

        if (users.Options.SignIn.RequireConfirmedAccount)
            return RedirectToPage("RegisterConfirmation", new { email = Input.Email, returnUrl = ReturnUrl });

        await signIn.SignInAsync(user, isPersistent: false);
        return LocalRedirect(ReturnUrl!);
    }

    public class InputModel
    {
        [Required(ErrorMessage = "Introdu adresa de email.")]
        [EmailAddress(ErrorMessage = "Introdu o adresă de email validă.")]
        [Display(Name = "Adresă de email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Introdu parola.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola trebuie să aibă între {2} și {1} caractere.")]
        [DataType(DataType.Password)]
        [Display(Name = "Parolă")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirmă parola.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Parolele trebuie să coincidă.")]
        [Display(Name = "Confirmă parola")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
