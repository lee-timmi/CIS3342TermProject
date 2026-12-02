using Microsoft.AspNetCore.Mvc;
using HonestPlatesMVC.Models.Databases;
using HonestPlatesMVC.Models.Forms;
using HonestPlatesMVC.Models.WebAPI;

namespace HonestPlatesMVC.Controllers
{
    public class ReviewController : Controller
    {
        // Pages for logged-in users call this first. It returns null when someone is logged in;
        // otherwise it sends them to Log In (so the page can't be opened by typing its URL).
        private IActionResult CheckLoggedIn()
        {
            if (HttpContext.Session.GetInt32("UserID") == null)
            {
                TempData["Message"] = "Please log in to write or manage your reviews.";
                return RedirectToAction("Login", "Account");
            }
            return null;
        }

        // ---- GET methods ------
        [HttpGet] // Edit form; filled in with user's review
        public IActionResult Edit (int id)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                ReviewDB review = new ReviewDB();
                if (!review.LoadForEdit(id, userID))
                {
                    TempData["Message"] = "We couldn't find that review.";
                    return RedirectToAction("Dashboard", "Account");
                }

                ReviewForm form = new ReviewForm();
                form.ReviewID = review.ReviewID;
                form.RestaurantName = review.RestaurantName;
                form.ReviewText = review.ReviewText;
                form.FoodRating = review.FoodRating;
                form.ServiceRating = review.ServiceRating;
                form.AtmosphereRating = review.AtmosphereRating;
                form.PriceRating = review.PriceRating;
                form.HasPhoto = review.HasPhoto;

                // A date-and-time box wants "yyyy-MM-ddTHH:mm"; older reviews with no visit date stay blank
                if (review.VisitDateTime != DateTime.MinValue)
                {
                    form.VisitDate = review.VisitDateTime.ToString("yyyy-MM-ddTHH:mm");
                }

                return View(form);
            }
            catch (Exception)
            {
                TempData["Message"] = "Unable to load that review right now. Please try again later.";
                return RedirectToAction("Dashboard", "Account");
            }
        }

        [HttpGet] // Write a review form for restaurant id (empty; task 7 fills in a saved draft)
        public IActionResult Add(int id)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                // The restaurant comes from our Restaurants Web API (GET api/Restaurants/{id}); 0 = not found
                RestaurantsAPI api = new RestaurantsAPI();
                RestaurantDB restaurant = api.GetRestaurant(id);
                if (restaurant.RestaurantID == 0)
                {
                    TempData["Message"] = "We couldn't find that restaurant. Please search again.";
                    return RedirectToAction("Index", "Home");
                }

                // A rep can't review their own restaurant (TP_AddReview blocks it too)
                if (restaurant.RepresentativeUserID == userID)
                {
                    TempData["Message"] = "You can't review your own restaurant.";
                    return RedirectToAction("Profile", "Restaurant", new { id = id });
                }

                ReviewForm form = new ReviewForm();
                form.RestaurantID = restaurant.RestaurantID;
                form.RestaurantName = restaurant.Name;

                // A saved draft fills the form back in. Separate try, so a draft problem never blocks the form.
                try
                {
                    ReviewDraftDB draft = ReviewDraftDB.Load(userID, restaurant.RestaurantID);
                    if (draft != null)
                    {
                        form.LoadDraft(draft);
                        ViewBag.HasDraft = true;
                        ViewBag.DraftMessage = "Draft restored from " + draft.SavedDate.ToString("MMMM d 'at' h:mm tt") +
                                               ". Finish it and click Post review, or discard it to start over.";
                    }
                }
                catch (Exception)
                {
                    // No draft shown; the empty form still works
                }

                return View(form);
            }
            catch (Exception)
            {
                TempData["Message"] = "Unable to open the review form right now. Please try again later.";
                return RedirectToAction("Index", "Home");
            }
        }

        // ---- POST methods ----
        [HttpPost] // edit form; check and save review (only if user typed it)
        public IActionResult Edit (ReviewForm form)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }

            // Rules the attributes can't check: a real date, not in the future.
            DateTime visitDate = DateTime.MinValue;
            if (form.VisitDate != null && form.VisitDate != "")
            {
                if (!DateTime.TryParse(form.VisitDate, out visitDate))
                {
                    ModelState.AddModelError("VisitDate", "Enter a real date.");
                }
                else if (visitDate > DateTime.Now)
                {
                    ModelState.AddModelError("VisitDate", "The visit date can't be in the future.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            try
            {
                ReviewDB review = new ReviewDB();
                review.ReviewID = form.ReviewID;
                review.UserID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
                review.ReviewText = form.ReviewText;
                review.FoodRating = form.FoodRating;
                review.ServiceRating = form.ServiceRating;
                review.AtmosphereRating = form.AtmosphereRating;
                review.PriceRating = form.PriceRating;
                review.VisitDateTime = visitDate;
                review.RemovePhoto = form.RemovePhoto;

                if (!review.UpdateReview())
                {
                    ModelState.AddModelError("", "We couldn't save your review. Please try again.");
                    return View(form);
                }

                TempData["Message"] = "Your review of " + form.RestaurantName + " was updated.";
                return RedirectToAction("Dashboard", "Account");
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "We couldn't save your review right now. Please try again later.");
                return View(form);
            }
        }

        [HttpPost] // Write a review; check it, post it through the Reviews API, then back to the profile
        public IActionResult Add(ReviewForm form)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }

            // Rules the attributes can't check: a real visit date, not in the future, and the photo
            DateTime visitDate = DateTime.MinValue;
            if (form.VisitDate != null && form.VisitDate != "")
            {
                if (!DateTime.TryParse(form.VisitDate, out visitDate))
                {
                    ModelState.AddModelError("VisitDate", "Enter a real date.");
                }
                else if (visitDate > DateTime.Now)
                {
                    ModelState.AddModelError("VisitDate", "The visit date can't be in the future.");
                }
            }

            string photoError = form.PhotoError();
            if (photoError != "")
            {
                ModelState.AddModelError("Photo", photoError);
            }

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            try
            {
                ReviewDB review = new ReviewDB();
                review.RestaurantID = form.RestaurantID;
                review.UserID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
                review.ReviewText = form.ReviewText.Trim();
                review.FoodRating = form.FoodRating;
                review.ServiceRating = form.ServiceRating;
                review.AtmosphereRating = form.AtmosphereRating;
                review.PriceRating = form.PriceRating;
                review.VisitDateTime = visitDate;

                review.ImageData = form.PhotoBytes();
                if (review.ImageData != null)
                {
                    review.ImageType = form.Photo.ContentType.ToLower();
                }

                // POST api/Reviews: returns the new ReviewID, or 0 if it wasn't saved
                ReviewsAPI api = new ReviewsAPI();
                int newID = api.AddReview(review);
                if (newID == 0)
                {
                    ModelState.AddModelError("", "We couldn't post your review. Please check it and try again.");
                    return View(form);
                }

                // The review is posted, so its draft isn't needed anymore. A failed delete doesn't matter to the user.
                try
                {
                    ReviewDraftDB.Delete(review.UserID, form.RestaurantID);
                }
                catch (Exception)
                {
                }

                TempData["Message"] = "Thanks! Your review of " + form.RestaurantName + " was posted.";
                return RedirectToAction("Profile", "Restaurant", new { id = form.RestaurantID });
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "We couldn't post your review right now. Please try again later.");
                return View(form);
            }
        }

        [HttpPost] // Save draft button on Write a review: saves what's typed so far (not the photo) and shows the form again
        public IActionResult SaveDraft(ReviewForm form)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }

            // A draft can be unfinished, so the form's "required" rules don't apply here.
            // Clearing ModelState also makes the page show the values below instead of what was posted.
            ModelState.Clear();

            if (form.RestaurantID <= 0)
            {
                TempData["Message"] = "We couldn't find that restaurant. Please search again.";
                return RedirectToAction("Index", "Home");
            }
            if (form.ReviewText != null && form.ReviewText.Length > 2000)
            {
                ModelState.AddModelError("ReviewText", "Reviews are up to 2000 characters. Shorten it to save a draft.");
                return View("Add", form);
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                ReviewDraftDB draft = form.ToDraft();
                if (draft.Save(userID))
                {
                    // Show exactly what was saved (e.g. a rating outside 1-5 is blank)
                    form.LoadDraft(draft);
                    ViewBag.HasDraft = true;
                    ViewBag.DraftMessage = "Draft saved. You can leave this page and finish it later from " +
                                           form.RestaurantName + "'s profile. Photos aren't saved with drafts.";
                }
                else
                {
                    ModelState.AddModelError("", "We couldn't save your draft. Please try again.");
                }
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "We couldn't save your draft right now. Please try again later.");
            }

            return View("Add", form);
        }

        [HttpPost] // Discard draft button on Write a review: deletes the draft and shows an empty form
        public IActionResult DiscardDraft(int restaurantID)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                ReviewDraftDB.Delete(userID, restaurantID);
                TempData["DraftMessage"] = "Draft discarded.";
            }
            catch (Exception)
            {
                TempData["DraftMessage"] = "We couldn't discard your draft right now. Please try again later.";
            }

            return RedirectToAction("Add", new { id = restaurantID });
        }

        // GET /Review/AddRestaurant: the "Can't find the restaurant?" form (Prof. Pascucci's request).
        // Logged-in users only, like Write a review.
        [HttpGet]
        public IActionResult AddRestaurant()
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }
            return View(new NewRestaurantForm());
        }

        // POST /Review/AddRestaurant: saves the restaurant with no rep, then opens Write a review for it.
        [HttpPost]
        public IActionResult AddRestaurant(NewRestaurantForm form)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            try
            {
                RestaurantDB restaurant = new RestaurantDB();
                restaurant.RepresentativeUserID = 0;         
                restaurant.Name = form.Name.Trim();
                restaurant.Cuisine = form.Cuisine.Trim();
                restaurant.Street = form.Street.Trim();
                restaurant.City = form.City.Trim();
                restaurant.State = form.State.Trim().ToUpper();
                restaurant.Zip = form.Zip.Trim();

                restaurant.Phone = "";
                if (form.Phone != null)
                {
                    restaurant.Phone = form.Phone.Trim();
                }
                restaurant.Description = "Added by an Honest Plates reviewer.";
                if (form.Description != null && form.Description.Trim() != "")
                {
                    restaurant.Description = form.Description.Trim();
                }

                if (!restaurant.AddRestaurant())
                {
                    ModelState.AddModelError("", "We couldn't add that restaurant. Please try again.");
                    return View(form);
                }

                TempData["DraftMessage"] = "Thanks! " + restaurant.Name + " was added to Honest Plates. Now write your review.";

                return RedirectToAction("Add", new { id = restaurant.RestaurantID });
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "We couldn't add that restaurant right now. Please try again later.");
                return View(form);
            }
        }

        [HttpPost]
        public IActionResult Vote (int reviewID, int restaurantID, bool helpful)
        {
            string voted = HttpContext.Session.GetString("VotedReviews");
            if (voted == null)
            {
                voted = ",";
            }

            if (voted.Contains("," + reviewID + ","))
            {
                TempData["Message"] = "You already voted on that review.";
            }
            else
            {
                try
                {
                    ReviewDB review = new ReviewDB();
                    if (review.AddVote(reviewID, helpful))
                    {
                        HttpContext.Session.SetString("VotedReviews", voted + reviewID + ",");
                    }
                    else
                    {
                        TempData["Message"] = "We couldn't record your vote. Please try again.";
                    }
                }
                catch (Exception)
                {
                    TempData["Message"] = "We couldn't record your vote. Please try again.";
                }
            }

            return RedirectToAction("Profile", "Restaurant", new { id = restaurantID }, "review" + reviewID);
        }


        [HttpPost] // Delete review; return to dashboard after
        public IActionResult Delete(int id)
        {
            IActionResult blocked = CheckLoggedIn();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                ReviewDB review = new ReviewDB();
                if (review.DeleteReview(id, userID))
                {
                    TempData["Message"] = "Your review was deleted.";
                }
                else
                {
                    TempData["Message"] = "We couldn't find that review.";
                }
            }
            catch (Exception)
            {
                TempData["Message"] = "We couldn't delete your review right now. Please try again later.";
            }

            return RedirectToAction("Dashboard", "Account");
        }
    }
}
