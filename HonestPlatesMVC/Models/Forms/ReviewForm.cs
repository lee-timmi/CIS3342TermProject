using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using HonestPlatesMVC.Models.Databases;
using HonestPlatesMVC.Models.Tools;

namespace HonestPlatesMVC.Models.Forms
{
    public class ReviewForm
    {
        public int ReviewID { get; set; }

        // Shown on the page only ("Edit your review of ..."); kept in a hidden field for post-backs
        public string RestaurantName { get; set; }

        [Required(ErrorMessage = "Write your review.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "Reviews are 10 to 2000 characters.")]
        public string ReviewText { get; set; }

        // Each rating is 1 to 5. No choice posts nothing, so it stays 0 and fails the range.
        [Range(1, 5, ErrorMessage = "Rate the food.")]
        public int FoodRating { get; set; }

        [Range(1, 5, ErrorMessage = "Rate the service.")]
        public int ServiceRating { get; set; }

        [Range(1, 5, ErrorMessage = "Rate the atmosphere.")]
        public int AtmosphereRating { get; set; }

        [Range(1, 5, ErrorMessage = "Rate the price.")]
        public int PriceRating { get; set; }

        // "yyyy-MM-ddTHH:mm" from a date-and-time box. The controller turns it into a DateTime and checks it isn't in the future.
        [Required(ErrorMessage = "Enter the date you visited.")]
        public string VisitDate { get; set; }

        // Photo: HasPhoto only decides if the "Remove photo" box shows
        public bool HasPhoto { get; set; }
        public bool RemovePhoto { get; set; }

        // Write a review: which restaurant it's for (a hidden field), and the optional photo
        public int RestaurantID { get; set; }
        public IFormFile Photo { get; set; }

        // "" when the photo is fine or there isn't one; otherwise the message to show under the photo box.
        // The rules are in PhotoFile, shared with the Photo manager.
        public string PhotoError()
        {
            if (Photo == null || Photo.Length == 0)
            {
                return "";
            }

            string problem = PhotoFile.Problem(Photo);
            if (problem == "")
            {
                return "";
            }
            return "That photo can't be used: " + problem + ". Choose a .jpg, .png or .gif under 1 MB.";
        }

        // The photo as bytes for the database, or null when there isn't one.
        public byte[] PhotoBytes()
        {
            if (Photo == null || Photo.Length == 0)
            {
                return null;
            }
            return PhotoFile.ToBytes(Photo);
        }


        // ---- Review drafts (task 7) ----

        // This form as a draft to save. Ratings that aren't 1-5 and dates that aren't real are left blank,
        // so a draft never holds junk. The photo isn't part of a draft.
        public ReviewDraftDB ToDraft()
        {
            ReviewDraftDB draft = new ReviewDraftDB();
            draft.RestaurantID = RestaurantID;
            draft.FoodRating = RatingOrZero(FoodRating);
            draft.ServiceRating = RatingOrZero(ServiceRating);
            draft.AtmosphereRating = RatingOrZero(AtmosphereRating);
            draft.PriceRating = RatingOrZero(PriceRating);

            if (ReviewText != null)
            {
                draft.ReviewText = ReviewText;
            }

            DateTime visit;
            if (VisitDate != null && DateTime.TryParse(VisitDate, out visit))
            {
                draft.VisitDate = visit.ToString("yyyy-MM-ddTHH:mm");
            }
            return draft;
        }

        // Fills this form back in from a saved draft
        public void LoadDraft(ReviewDraftDB draft)
        {
            FoodRating = draft.FoodRating;
            ServiceRating = draft.ServiceRating;
            AtmosphereRating = draft.AtmosphereRating;
            PriceRating = draft.PriceRating;
            ReviewText = draft.ReviewText;
            VisitDate = draft.VisitDate;
        }

        private int RatingOrZero(int rating)
        {
            if (rating < 1 || rating > 5)
            {
                return 0;
            }
            return rating;
        }
    }
}
