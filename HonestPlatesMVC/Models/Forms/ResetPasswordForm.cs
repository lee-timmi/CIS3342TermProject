using System.ComponentModel.DataAnnotations;

namespace HonestPlatesMVC.Models.Forms
{
    // Account recovery, page 3 of 3 (forgot password path).
    // Came from Murach's ASP.NET Core MVC, Chapter 11 Page 401 on validation attributes.

    // Page 3 (forgot password): new password, typed twice.
    public class ResetPasswordForm
    {
        [Required(ErrorMessage = "Choose a new password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Passwords are at least 8-characters.")]
        public string? NewPassword { get; set; }

        [Required(ErrorMessage = "Type your password again.")]
        [Compare("NewPassword", ErrorMessage = "The passwords don't match.")]
        public string? ConfirmPassword { get; set; }
    }
}
