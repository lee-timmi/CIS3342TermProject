using System.ComponentModel.DataAnnotations;

namespace HonestPlatesMVC.Models.Forms
{
    // Account recovery, page 2 of 3.
    // Came from Murach's ASP.NET Core MVC, Chapter 11 Page 401 on validation attributes.

    // Page 2: Answer randomly selected security question
    public class QuestionForm
    {
        public string? QuestionText { get; set; } // shown on the page; not used for checking

        [Required(ErrorMessage = "Enter your answer.")]
        [StringLength(100)]
        public string? Answer { get; set; }
    }
}
