using Microsoft.AspNetCore.Mvc;
using System.Data;
using HonestPlatesMVC.Models.Databases;

namespace HonestPlatesMVC.Controllers.WebAPI
{
    /*
     * The Reviews Web API: one job, review data (Thimmy's Restaurants API does restaurants).
       Every URL starts with api/Reviews.
       Set up the same way as RestaurantsController.
       Came from Prof. Pascucci's CIS3342 site: ASP.NET Core Web API Example (TeamsController).
    */
    [Produces("application/json")]
    [Route("api/[controller]")]

    public class ReviewsController : Controller
    {
        // GET Methods

        // GET api/Reviews/Restaurant/36: every review for one restaurant, newest first.
        // An empty list when the restaurant has no reviews (or doesn't exist).
        [HttpGet("Restaurant/{restaurantID}")]
        public List<ReviewDB> GetReviewsForRestaurant(int restaurantID)
        {
            ReviewDB review = new ReviewDB();
            DataTable rows = review.GetReviewsForRestaurant(restaurantID);

            // TP_GetReviews doesn't return RestaurantID, so fill it in from the URL
            List<ReviewDB> reviews = ToList(rows);
            foreach (ReviewDB item in reviews)
            {
                item.RestaurantID = restaurantID;
            }
            return reviews;
        }

        // GET api/Reviews/User/12: every review one user wrote, newest first, with the restaurant's name.
        [HttpGet("User/{userID}")]
        public List<ReviewDB> GetReviewsByUser(int userID)
        {
            ReviewDB review = new ReviewDB();
            DataTable rows = review.GetReviewsByUser(userID);

            // TP_GetMyReviews doesn't return UserID, so fill it in from the URL
            List<ReviewDB> reviews = ToList(rows);
            foreach (ReviewDB item in reviews)
            {
                item.UserID = userID;
            }
            return reviews;
        }

        // POST Methods

        // POST api/Reviews (JSON body): adds a review. A photo can be sent as ImageData (base64) + ImageType.
        // Returns the new ReviewID, or 0 if it wasn't added (bad fields, or a rep reviewing their own restaurant).
        [HttpPost]
        public int AddReview([FromBody] ReviewDB review)
        {
            return SaveNewReview(review);
        }

        // POST api/Reviews/Form (form data): the same as above, for callers that send form fields.
        // Form fields can't carry the photo bytes, so this version adds the review without a photo.
        [HttpPost("Form")]
        public int AddReviewForm([FromForm] ReviewDB review)
        {
            return SaveNewReview(review);
        }

        // PUT Methods

        // PUT api/Reviews/15 (JSON body): saves changes to a review.
        // Returns true if saved; false if the fields are bad or the review isn't this UserID's.
        [HttpPut("{id}")]
        public Boolean UpdateReview(int id, [FromBody] ReviewDB review)
        {
            if (!IsValid(review))
            {
                return false;
            }

            review.ReviewID = id;
            return review.UpdateReview();    // TP_UpdateReview only changes it if UserID wrote it
        }

        // PUT api/Reviews/15/Response (form data: representativeUserID, responseText): saves a rep's response.
        // Returns true if saved; false if the review isn't on this rep's restaurant. A blank response clears it.
        [HttpPut("{id}/Response")]
        public Boolean SaveResponse(int id, [FromForm] int representativeUserID, [FromForm] string responseText)
        {
            if (representativeUserID <= 0)
            {
                return false;
            }
            if (responseText != null && responseText.Length > 2000)
            {
                return false;
            }

            ReviewDB review = new ReviewDB();
            return review.SaveResponse(id, representativeUserID, responseText);
        }

        // DELETE Method

        // DELETE api/Reviews/15?userID=12: deletes a review.
        // Returns true if deleted; false if the review isn't this user's.
        [HttpDelete("{id}")]
        public Boolean DeleteReview(int id, int userID)
        {
            if (userID <= 0)
            {
                return false;
            }

            ReviewDB review = new ReviewDB();
            return review.DeleteReview(id, userID);
        }

        // Methods

        private int SaveNewReview(ReviewDB review)
        {
            if (!IsValid(review) || review.RestaurantID <= 0)
            {
                return 0;
            }

            // Only jpg/png/gif photos under 1 MB; anything else is dropped and the review is saved without it
            if (review.ImageData != null && review.ImageData.Length > 0)
            {
                string type = review.ImageType;
                if (type == null)
                {
                    type = "";
                }
                type = type.ToLower();

                if (review.ImageData.Length > RestaurantImageDB.MaxImageBytes ||
                    (type != "image/jpeg" && type != "image/png" && type != "image/gif"))
                {
                    review.ImageData = null;
                    review.ImageType = "";
                }
            }

            return review.AddReview();
        }

        // The rules every new or edited review must pass (the web page checks them too).
        private bool IsValid(ReviewDB review)
        {
            if (review == null || review.UserID <= 0)
            {
                return false;
            }
            if (review.ReviewText == null || review.ReviewText.Trim().Length < 10 || review.ReviewText.Length > 2000)
            {
                return false;
            }
            if (!InRange(review.FoodRating) || !InRange(review.ServiceRating) ||
                !InRange(review.AtmosphereRating) || !InRange(review.PriceRating))
            {
                return false;
            }
            if (review.VisitDateTime > DateTime.Now)
            {
                return false;
            }
            return true;
        }

        private bool InRange(int rating)
        {
            return rating >= 1 && rating <= 5;
        }

        private List<ReviewDB> ToList(DataTable rows)
        {
            List<ReviewDB> reviews = new List<ReviewDB>();
            foreach (DataRow row in rows.Rows)
            {
                reviews.Add(ReviewDB.FromRow(row));
            }
            return reviews;
        }
    }
}
