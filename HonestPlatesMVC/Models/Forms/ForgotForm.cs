using System.ComponentModel.DataAnnotations;

namespace HonestPlatesMVC.Models.Forms
{
    // Account recovery, page 1 of 3 (with QuestionForm and ResetPasswordForm).
    // Came from Murach's ASP.NET Core MVC, Chapter 11 Page 401 on validation attributes.

    // Page 1: What did user forget, and email (username path) or username (password path)
    public class ForgotForm
    {
        [Required(ErrorMessage = "Choose whether you forgot username or password.")]
        public string? Mode { get; set; } // username or password

        [Required(ErrorMessage = "Enter your email or username.")]
        [StringLength(100)]
        public string? Lookup { get; set; } // email (forgot username), or username (forgot password)
    }
}
