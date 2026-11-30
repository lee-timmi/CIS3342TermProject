using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using HonestPlates.Data.Models;
using HonestPlates.Web.Models;
using System.Data;

namespace HonestPlates.Web.Controllers
{
    public class RestaurantController : Controller
    {
        /* 
           Rep-only pages call this first. It returns null when a Representative is logged in;
           otherwise it returns where to send the user (so the page can't be opened by typing its URL).
           Came from Murach's ASP.NET Core MVC, Chapter 9 Page 327 on working with session state.
           Came from Murach's ASP.NET Core MVC, Chapter 8 Page 306 on using TempData.
        */
        private IActionResult CheckRepresentative()
        {
            if (HttpContext.Session.GetInt32("UserID") == null)
            {
                TempData["Message"] = "Please login as a Restaurant Representative to open that page.";
                return RedirectToAction("Login", "Account");
            }

            if (HttpContext.Session.GetString("UserType") != "Representative")
            {
                TempData["Message"] = "Only restaurant representative can open that page.";
                return RedirectToAction("Dashboard", "Account");
            }

            return null;
        }

        /* 
         * Manage (GET): Add (rep has no restaurant yet) or Edit (fills in their restaurant + hours).
                  (POST): Checks the form, then adds or updates the rep's restaurant and saves all 7 days.
         */
        [HttpGet]
        public IActionResult Manage()
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            RestaurantForm form = new RestaurantForm();

            try
            {
                Restaurant restaurant = new Restaurant();
                DataTable mine = restaurant.GetRestaurantByRep(userID);

                if (mine.Rows.Count > 0)
                {
                    restaurant.LoadByID(Convert.ToInt32(mine.Rows[0]["RestaurantID"]));
                    form.RestaurantID = restaurant.RestaurantID;
                    form.Name = restaurant.Name;
                    form.Street = restaurant.Street;
                    form.City = restaurant.City;
                    form.State = restaurant.State;
                    form.Zip = restaurant.Zip;
                    form.Cuisine = restaurant.Cuisine;
                    form.Description = restaurant.Description;
                    form.Phone = restaurant.Phone;
                    form.Website = restaurant.Website;
                    form.SocialMedia = restaurant.SocialMedia;
                    form.Owner = restaurant.Owner;


                    // Photo manager: the rep's current photos (TP_GetPhotos)
                    RestaurantImage images = new RestaurantImage();
                    ViewBag.Photos = images.GetImagesForRestaurant(restaurant.RestaurantID);

                    // TIME columns come back as "11:00:00"; a time box wants "11:00"
                    foreach (DataRow row in restaurant.GetHours().Rows)
                    {
                        int day = Convert.ToInt32(row["DayOfWeek"]);
                        form.Closed[day] = Convert.ToBoolean(row["IsClosed"]);
                        if (row["OpenTime"] != DBNull.Value && row["CloseTime"] != DBNull.Value)
                        {
                            form.OpenTime[day] = DateTime.Parse(row["OpenTime"].ToString()).ToString("HH:mm");
                            form.CloseTime[day] = DateTime.Parse(row["CloseTime"].ToString()).ToString("HH:mm");
                        }
                    }
                }
            }
            catch (Exception)
            {
                ViewBag.Error = "Unable to load your restaurant right now. Please try again later.";
            }

            return View(form);
        }

        [HttpPost]
        public IActionResult Manage(RestaurantForm form)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            // Rules the attributes can't check: an open day needs both times.
            // Came from Murach's ASP.NET Core MVC, Chapter 11 Page 407 on setting validation messages in code.
            for (int i = 0; i < 7; i++)
            {
                if (!form.Closed[i] && (form.OpenTime[i] == null || form.OpenTime[i] == "" ||
                    form.CloseTime[i] == null || form.CloseTime[i] == ""))
                {
                    ModelState.AddModelError("", RestaurantForm.DayNames[i] + " needs an open and close time, or check Closed.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                Restaurant restaurant = new Restaurant();
                restaurant.RepresentativeUserID = userID;
                restaurant.Name = form.Name;
                restaurant.Street = form.Street;
                restaurant.City = form.City;
                restaurant.State = form.State.ToUpper();
                restaurant.Zip = form.Zip;
                restaurant.Cuisine = form.Cuisine;
                restaurant.Description = form.Description;
                restaurant.Phone = form.Phone;
                restaurant.Website = form.Website;
                restaurant.SocialMedia = form.SocialMedia;
                restaurant.Owner = form.Owner;

                // double check the representative id
                DataTable mine = restaurant.GetRestaurantByRep(userID);

                // Saving goes through our Restaurants Web API: PUT (form data) to edit, POST (JSON) to add.
                RestaurantsApi api = new RestaurantsApi();
                bool saved;
                if (mine.Rows.Count > 0)
                {
                    restaurant.RestaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);
                    saved = api.UpdateRestaurant(restaurant);
                }
                else
                {
                    // The API sends the restaurant back with its new RestaurantID (0 = not added).
                    // Came from Prof. Pascucci's CIS3342 site: TeamWebAPI_Example2 (POST an object as JSON).
                    Restaurant added = api.AddRestaurant(restaurant);
                    restaurant.RestaurantID = added.RestaurantID;
                    saved = added.RestaurantID > 0;
                }

                if (!saved)
                {
                    ModelState.AddModelError("", "We couldn't save your restaurant. Please try again.");
                    return View(form);
                }

                // All 7 days in one API call (PUT api/Restaurants/{id}/Hours, JSON)
                RestaurantHours hours = new RestaurantHours();
                hours.RepresentativeUserID = userID;
                hours.Closed = form.Closed;
                hours.OpenTime = form.OpenTime;
                hours.CloseTime = form.CloseTime;

                if (!api.SaveHours(restaurant.RestaurantID, hours))
                {
                    ModelState.AddModelError("", "Your details were saved, but the hours weren't. Please try again.");
                    return View(form);
                }

                TempData["Message"] = restaurant.Name + " was saved.";
                return RedirectToAction("Dashboard", "Account");
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "We couldn't save your restaurant right now. Please try again later.");
                return View(form);
            }
        }

        /* Photo manager (on the Manage page).
        UploadPhotos (POST): checks each file, saves the good ones, and lists which were saved and which were skipped.
        DeletePhoto (POST): deletes one photo through the Restaurants Web API.
        Came from Project 2: ManageRestaurant.aspx's photo upload.*/
        [HttpPost]
        public IActionResult UploadPhotos(List<IFormFile> files, string category, List<string> categories, string caption)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            // Only the three kinds the profile uses; anything else is treated as Gallery
            if (category != "Logo" && category != "Profile" && category != "Gallery")
            {
                category = "Gallery";
            }
            if (caption == null)
            {
                caption = "";
            }
            caption = caption.Trim();

            if (files == null || files.Count == 0)
            {
                TempData["PhotoMessage"] = "Choose at least one photo to upload.";
                return RedirectToAction("Manage", "Restaurant", null, "photos");
            }
            if (caption.Length > 200)
            {
                TempData["PhotoMessage"] = "Captions can be up to 200 characters.";
                return RedirectToAction("Manage", "Restaurant", null, "photos");
            }

            try
            {
                Restaurant restaurant = new Restaurant();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count == 0)
                {
                    TempData["PhotoMessage"] = "Save your restaurant's details first, then add photos.";
                    return RedirectToAction("Manage");
                }
                int restaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);

                // One line per file: "name" for saved ones, "name: reason" for skipped ones
                string saved = "";
                string skipped = "";
                bool savedLogo = false;
                bool savedProfile = false;
                RestaurantImage image = new RestaurantImage();

                for (int i = 0; i < files.Count; i++)
                {
                    IFormFile file = files[i];
                    string name = Path.GetFileName(file.FileName);
                    string problem = PhotoFile.Problem(file);

                    // Several photos: each has its own "Use as" choice, in the same order as the files.
                    // One photo (or no choices sent): the single "Use as" box is used, like before.
                    string fileCategory = category;
                    if (categories != null && categories.Count == files.Count)
                    {
                        fileCategory = categories[i];
                        if (fileCategory != "Logo" && fileCategory != "Profile" && fileCategory != "Gallery")
                        {
                            fileCategory = "Gallery";
                        }
                    }

                    // A restaurant has one Logo and one Profile photo, so only the first good one of each is kept
                    if (problem == "" && ((fileCategory == "Logo" && savedLogo) || (fileCategory == "Profile" && savedProfile)))
                    {
                        problem = "only one " + fileCategory + " photo is kept, so the first one was used";
                    }

                    if (problem != "")
                    {
                        skipped = skipped + name + ": " + problem + "\n";
                        continue;
                    }

                    if (image.AddPhoto(restaurantID, PhotoFile.ToBytes(file), file.ContentType.ToLower(), caption, fileCategory))
                    {
                        saved = saved + name + " (" + fileCategory + ")\n";
                        if (fileCategory == "Logo")
                        {
                            savedLogo = true;
                        }
                        if (fileCategory == "Profile")
                        {
                            savedProfile = true;
                        }
                    }
                    else
                    {
                        skipped = skipped + name + ": it couldn't be saved, please try again\n";
                    }
                }

                TempData["PhotosSaved"] = saved.Trim();
                TempData["PhotosSkipped"] = skipped.Trim();
            }
            catch (Exception)
            {
                TempData["PhotoMessage"] = "We couldn't upload your photos right now. Please try again later.";
            }

            return RedirectToAction("Manage", "Restaurant", null, "photos");
        }

        [HttpPost]
        public IActionResult DeletePhoto(int imageID)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                Restaurant restaurant = new Restaurant();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count > 0)
                {
                    int restaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);

                    // DELETE api/Restaurants/{id}/Photos/{imageID}: false if it isn't this rep's photo
                    RestaurantsApi api = new RestaurantsApi();
                    if (api.DeletePhoto(restaurantID, imageID, userID))
                    {
                        TempData["PhotoMessage"] = "The photo was deleted.";
                    }
                    else
                    {
                        TempData["PhotoMessage"] = "We couldn't find that photo on your restaurant.";
                    }
                }
            }
            catch (Exception)
            {
                TempData["PhotoMessage"] = "We couldn't delete that photo right now. Please try again later.";
            }

            return RedirectToAction("Manage", "Restaurant", null, "photos");
        }

        // GET: the rep's own menu (left) and an OpenMenu lookup to use as a reference (right).
        // Nothing from OpenMenu is saved (OpenMenu API terms 3.2.1).
        [HttpGet]
        public IActionResult Menu(string search, string zip, string openMenuID, string useSection, string useName,
                                    string useDescription, string usePrice)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            try
            {
                if (!LoadMenuPage(search, zip, openMenuID))
                {
                    TempData["Message"] = "Add your restaurant first, then you can enter its menu.";
                    return RedirectToAction("Manage");
                }
            }
            catch (Exception)
            {
                ViewBag.Error = "Unable to load your menu right now. Please try again later.";
            }

            MenuItemForm form = new MenuItemForm();
            if (useName != null)
            {
                form.Section = useSection;
                form.ItemName = useName;
                form.Description = useDescription;
                form.Price = usePrice;
                ViewBag.UsedMessage = "\"" + useName + "\" is in the form below. Check it, fix anything, then click Add item.";
            }

            return View(form);
        }

        // GET /Restaurant/SuggestPrice: the "Suggest a price" button next to the item name on the Menu page.
        // It sends the whole Add item form, so everything the rep typed is still there when the page comes back.
        [HttpGet]
        public IActionResult SuggestPrice(MenuItemForm form)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            // Not adding the item yet, so the form's "required" rules don't apply
            ModelState.Clear();
            if (form == null)
            {
                form = new MenuItemForm();
            }

            try
            {
                if (!LoadMenuPage(null, null, null))
                {
                    TempData["Message"] = "Add your restaurant first, then you can enter its menu.";
                    return RedirectToAction("Manage");
                }

                string dishName = "";
                if (form.ItemName != null)
                {
                    dishName = form.ItemName.Trim();
                }

                if (dishName == "")
                {
                    ViewBag.PriceSuggestion = "Type the item's name first, then click Suggest a price.";
                }
                else if (dishName.Length > 150)
                {
                    ViewBag.PriceSuggestion = "The name can be up to 150 characters.";
                }
                else
                {
                    int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
                    Restaurant restaurant = new Restaurant();
                    DataTable mine = restaurant.GetRestaurantByRep(userID);
                    int restaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);

                    MenuItem item = new MenuItem();
                    PriceSuggestion suggestion = item.GetPriceSuggestion(dishName, restaurantID);
                    ViewBag.PriceSuggestion = suggestion.Summary();
                }
            }
            catch (Exception)
            {
                ViewBag.Error = "Unable to suggest a price right now. Please try again later.";
            }

            return View("Menu", form);
        }

        // POST /Restaurant/AddMenuItem: adds one item the rep typed in.
        [HttpPost]
        public IActionResult AddMenuItem(MenuItemForm form)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            // Price is optional; if given it must fit DECIMAL(6,2).
            // Came from Murach's ASP.NET Core MVC, Chapter 11 Page 407 on setting validation messages in code.
            decimal price = 0;
            bool hasPrice = false;
            if (form.Price != null && form.Price.Trim() != "")
            {
                if (!decimal.TryParse(form.Price.Trim().Replace("$", ""), out price) || price < 0 || price > 9999.99m)
                {
                    ModelState.AddModelError("Price", "Enter a price like 7.49 (up to 9999.99), or leave it blank.");
                }
                else
                {
                    hasPrice = true;
                }
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                if (!ModelState.IsValid)
                {
                    LoadMenuPage(null, null, null);
                    return View("Menu", form);
                }

                Restaurant restaurant = new Restaurant();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count == 0)
                {
                    return RedirectToAction("Manage");
                }

                MenuItem item = new MenuItem();
                item.RestaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);
                item.Section = form.Section.Trim();
                item.ItemName = form.ItemName.Trim();
                item.Description = form.Description;
                item.Price = price;
                item.HasPrice = hasPrice;

                if (item.AddMenuItem(userID))
                {
                    TempData["Message"] = item.ItemName + " was added to your menu.";
                }
                else
                {
                    TempData["Message"] = "We couldn't add that item. Please try again.";
                }
            }
            catch (Exception)
            {
                TempData["Message"] = "We couldn't add that item right now. Please try again later.";
            }

            return RedirectToAction("Menu");
        }

        // POST /Restaurant/DeleteMenuItem/12: removes one item (only if it's on this rep's menu).
        [HttpPost]
        public IActionResult DeleteMenuItem(int id)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            try
            {
                MenuItem item = new MenuItem();
                if (item.DeleteMenuItem(id, userID))
                {
                    TempData["Message"] = "The item was removed from your menu.";
                }
                else
                {
                    TempData["Message"] = "We couldn't find that item.";
                }
            }
            catch (Exception)
            {
                TempData["Message"] = "We couldn't remove that item right now. Please try again later.";
            }

            return RedirectToAction("Menu");
        }

        /* Responses (GET): every review of the rep's restaurant, newest first, with a response box on each.
        (POST SaveResponse): saves one response through the Reviews API, then reloads the page.
        Came from Project 2: RespondToReviews.aspx.*/
        [HttpGet]
        public IActionResult Responses()
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            List<Review> reviews = new List<Review>();

            try
            {
                Restaurant restaurant = new Restaurant();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count == 0)
                {
                    TempData["Message"] = "Add your restaurant first, then you can respond to its reviews.";
                    return RedirectToAction("Dashboard", "Account");
                }

                int restaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);
                ViewBag.RestaurantID = restaurantID;
                ViewBag.RestaurantName = mine.Rows[0]["RestaurantName"].ToString();

                // The reviews come from our Reviews Web API (GET api/Reviews/Restaurant/{id}), already newest first
                ReviewsApi api = new ReviewsApi();
                reviews = api.GetReviewsForRestaurant(restaurantID);

                int needsResponse = 0;
                foreach (Review review in reviews)
                {
                    if (review.ResponseText == "")
                    {
                        needsResponse++;
                    }
                }
                ViewBag.NeedsResponse = needsResponse;
            }
            catch (Exception)
            {
                ViewBag.Error = "Unable to load your reviews right now. Please try again later.";
            }

            return View(reviews);
        }

        [HttpPost]
        public IActionResult SaveResponse(int reviewID, string responseText)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            if (responseText == null)
            {
                responseText = "";
            }
            responseText = responseText.Trim();

            if (responseText.Length > 2000)
            {
                TempData["Message"] = "Responses can be up to 2000 characters. Please shorten yours.";
            }
            else
            {
                try
                {
                    // PUT api/Reviews/{id}/Response: false if the review isn't on this rep's restaurant
                    ReviewsApi api = new ReviewsApi();
                    if (!api.SaveResponse(reviewID, userID, responseText))
                    {
                        TempData["Message"] = "We couldn't find that review on your restaurant.";
                    }
                    else if (responseText == "")
                    {
                        TempData["Message"] = "Your response was removed.";
                    }
                    else
                    {
                        TempData["Message"] = "Your response was saved. Diners can see it on your profile.";
                    }
                }
                catch (Exception)
                {
                    TempData["Message"] = "We couldn't save your response right now. Please try again later.";
                }
            }

            // Back to the same review on the page (#review15), so the rep doesn't lose their place
            return RedirectToAction("Responses", "Restaurant", null, "review" + reviewID);
        }

        /*
 * Reservations (GET): every reservation for the rep's restaurant, upcoming first, with Confirm, Change and Cancel.
   ConfirmReservation / ChangeReservation / CancelReservation (POST): change one, email the customer, reload the page.
   Came from Project 2: ManageReservations.aspx.
 */
        [HttpGet]
        public IActionResult Reservations()
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                Restaurant restaurant = new Restaurant();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count == 0)
                {
                    TempData["Message"] = "Add your restaurant first, then you can manage its reservations.";
                    return RedirectToAction("Dashboard", "Account");
                }

                ViewBag.RestaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);
                ViewBag.RestaurantName = mine.Rows[0]["RestaurantName"].ToString();

                Reservation reservation = new Reservation();
                ViewBag.Reservations = reservation.GetReservations(userID);
            }
            catch (Exception)
            {
                ViewBag.Error = "Unable to load your reservations right now. Please try again later.";
            }

            return View();
        }

        [HttpPost]
        public IActionResult ConfirmReservation(int id)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                Reservation reservation = new Reservation();
                if (!reservation.LoadForRep(id, userID))
                {
                    TempData["Message"] = "We couldn't find that reservation on your restaurant.";
                }
                else if (reservation.Status == "Cancelled")
                {
                    TempData["Message"] = "That reservation was cancelled, so it can't be confirmed.";
                }
                else if (reservation.ReservationDateTime < DateTime.Now)
                {
                    TempData["Message"] = "That reservation has already passed.";
                }
                else
                {
                    reservation.Status = "Confirmed";
                    if (reservation.UpdateReservation(userID))
                    {
                        TempData["Message"] = reservation.ContactName + "'s reservation is confirmed." + EmailCustomer(reservation, "confirmed");
                    }
                    else
                    {
                        TempData["Message"] = "We couldn't confirm that reservation. Please try again.";
                    }
                }
            }
            catch (Exception)
            {
                TempData["Message"] = "We couldn't confirm that reservation right now. Please try again later.";
            }

            return RedirectToAction("Reservations", "Restaurant", null, "reservation" + id);
        }

        // date is "yyyy-MM-dd" and time is "HH:mm", like the Make a reservation page.
        // A change made by the restaurant also confirms the reservation.
        [HttpPost]
        public IActionResult ChangeReservation(int id, string date, string time, int partySize)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                Reservation reservation = new Reservation();
                if (!reservation.LoadForRep(id, userID))
                {
                    TempData["Message"] = "We couldn't find that reservation on your restaurant.";
                    return RedirectToAction("Reservations");
                }
                if (reservation.Status == "Cancelled")
                {
                    TempData["Message"] = "That reservation was cancelled, so it can't be changed.";
                    return RedirectToAction("Reservations", "Restaurant", null, "reservation" + id);
                }

                // The same rules as Make a reservation: a real date + time, in the future, while the restaurant is open
                string problem = "";
                DateTime when = DateTime.MinValue;
                if (date == null || time == null || !DateTime.TryParse(date + " " + time, out when))
                {
                    problem = "Pick a real date and time.";
                }
                else if (when <= DateTime.Now)
                {
                    problem = "The new time has to be in the future.";
                }
                else if (partySize < 1 || partySize > 20)
                {
                    problem = "Party size is 1 to 20.";
                }
                else
                {
                    problem = CheckOpen(reservation.RestaurantID, when);
                }

                if (problem != "")
                {
                    TempData["Message"] = "Not changed: " + problem;
                }
                else
                {
                    reservation.ReservationDateTime = when;
                    reservation.PartySize = partySize;
                    reservation.Status = "Confirmed";

                    if (reservation.UpdateReservation(userID))
                    {
                        TempData["Message"] = reservation.ContactName + "'s reservation was changed to " +
                                              when.ToString("dddd, MMMM d 'at' h:mm tt") + "." + EmailCustomer(reservation, "changed");
                    }
                    else
                    {
                        TempData["Message"] = "We couldn't change that reservation. Please try again.";
                    }
                }
            }
            catch (Exception)
            {
                TempData["Message"] = "We couldn't change that reservation right now. Please try again later.";
            }

            return RedirectToAction("Reservations", "Restaurant", null, "reservation" + id);
        }

        [HttpPost]
        public IActionResult CancelReservation(int id)
        {
            IActionResult blocked = CheckRepresentative();
            if (blocked != null)
            {
                return blocked;
            }

            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));

            try
            {
                Reservation reservation = new Reservation();
                if (!reservation.LoadForRep(id, userID))
                {
                    TempData["Message"] = "We couldn't find that reservation on your restaurant.";
                }
                else if (reservation.Status == "Cancelled")
                {
                    TempData["Message"] = "That reservation is already cancelled.";
                }
                else if (reservation.CancelReservation(id, userID))
                {
                    TempData["Message"] = reservation.ContactName + "'s reservation was cancelled." + EmailCustomer(reservation, "cancelled");
                }
                else
                {
                    TempData["Message"] = "We couldn't cancel that reservation. Please try again.";
                }
            }
            catch (Exception)
            {
                TempData["Message"] = "We couldn't cancel that reservation right now. Please try again later.";
            }

            return RedirectToAction("Reservations", "Restaurant", null, "reservation" + id);
        }

        // Restaurant Profile 5 represents "Restaurant #5"
        public IActionResult Profile(int id)
        {
            // Missing or non-number IDs arrives as 0
            if (id <= 0)
            {
                ViewBag.Error = "That restaurant link is invalid. Please search again.";
                return View();
            }

            Restaurant restaurant = null;
            try
            {
                // The restaurant's details come from our Restaurants Web API (GET api/Restaurants/{id}).
                RestaurantsApi api = new RestaurantsApi();
                restaurant = api.GetRestaurant(id);

                if (restaurant.RestaurantID == 0)
                {
                    ViewBag.Error = "Unable to find restaurant. It may have been removed.";
                    return View();
                }
                ViewBag.Hours = restaurant.GetHours();
            }
            catch (Exception)
            {
                ViewBag.Error = "Unable to load restaurant. Try again later.";
                return View();
            }

            // Recently viewed (serialization): only for logged-in users. Separate try, so it never breaks the profile.
            if (HttpContext.Session.GetInt32("UserID") != null)
            {
                try
                {
                    int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
                    UserHistory.RecordView(userID, id, restaurant.Name);
                }
                catch (Exception)
                {
                    // If the history can't be saved, the profile still shows normally
                }
            }


            // Reviews + the rating summary. Separate try, so if they fail the details still show.
            // Came from Project 2: RestaurantProfile.aspx.cs loading reviews in its own try/catch.
            try
            {
                ViewBag.Rating = restaurant.GetRatings();
                Review review = new Review();
                ViewBag.Reviews = review.GetReviewsForRestaurant(id);
            }
            catch (Exception)
            {
                ViewBag.ReviewsError = "Unable to load reviews right now. Please try again later.";
            }

            // Rating trend (Tri's learning opportunity): monthly averages drawn as a chart in C# with ScottPlot.
            // Separate try, so if the chart fails the rest of the profile still shows.
            try
            {
                DataTable months = Rating.GetMonthlyRatings(id);
                ViewBag.TrendMonths = months.Rows.Count;
                if (months.Rows.Count >= RatingChart.MinimumMonths)
                {
                    ViewBag.TrendChart = RatingChart.ToBase64Png(months);
                }
            }
            catch (Exception)
            {
                ViewBag.TrendError = "The rating trend isn't available right now.";
            }

            // Menu: the restaurant's menu items (TP_GetMenuItems).
            // Separate try, so the rest of the profile still shows.
            try
            {
                MenuItem menu = new MenuItem();
                ViewBag.MenuItems = menu.GetMenuItems(id);
            }
            catch (Exception)
            {
                // No menu section if it can't load
            }

            // Photos: the gallery, plus the Profile photo for the banner and the Logo.
            // Came from Project 2: ShowPhotos with RestaurantImage.FindImageID.
            try
            {
                RestaurantImage images = new RestaurantImage();
                DataTable photos = images.GetImagesForRestaurant(id);
                ViewBag.Photos = photos;
                ViewBag.ProfilePhotoID = images.FindImageID(photos, "Profile");
                ViewBag.LogoID = images.FindImageID(photos, "Logo");
            }
            catch (Exception)
            {

            }

            return View(restaurant);
        }

        // GET/POST for Reservation
        [HttpGet]
        public IActionResult Reserve(int id)
        {
            try
            {
                Reservation reservation = new Reservation();
                DataRow contact = reservation.GetRestaurantContact(id);
                if (contact == null)
                {
                    ViewBag.Error = "Unable to find that restaurant. Please search again.";
                    return View(new ReservationForm());
                }

                ReservationForm form = new ReservationForm();
                form.RestaurantID = id;
                form.RestaurantName = contact["RestaurantName"].ToString();
                if (HttpContext.Session.GetString("FirstName") != null)
                {
                    form.ContactName = HttpContext.Session.GetString("FirstName");
                }
                return View(form);
            }
            catch (Exception)
            {
                ViewBag.Error = "Reservations aren't working right now. Please try again later.";
                return View(new ReservationForm());
            }
        }

        [HttpPost]
        public IActionResult Reserve(ReservationForm form)
        {
            try
            {
                // Rules the attributes can't check: a real date + time, in the future, while the restaurant is open.
                // Came from Murach's ASP.NET Core MVC, Chapter 11 Page 407 on setting validation messages in code.
                DateTime when = DateTime.MinValue;
                if (form.Date != null && form.Time != null)
                {
                    if (!DateTime.TryParse(form.Date + " " + form.Time, out when))
                    {
                        ModelState.AddModelError("Date", "Pick a real date and time.");
                    }
                    else if (when <= DateTime.Now)
                    {
                        ModelState.AddModelError("Date", "The reservation has to be in the future.");
                    }
                    else
                    {
                        string hoursProblem = CheckOpen(form.RestaurantID, when);
                        if (hoursProblem != "")
                        {
                            ModelState.AddModelError("Time", hoursProblem);
                        }
                    }
                }

                if (!ModelState.IsValid)
                {
                    return View(form);
                }

                Reservation reservation = new Reservation();
                DataRow contact = reservation.GetRestaurantContact(form.RestaurantID);
                if (contact == null)
                {
                    ViewBag.Error = "Unable to find that restaurant. Please search again.";
                    return View(form);
                }

                reservation.RestaurantID = form.RestaurantID;
                reservation.RestaurantName = contact["RestaurantName"].ToString();
                if (HttpContext.Session.GetInt32("UserID") != null)
                {
                    reservation.UserID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
                }
                reservation.ContactName = form.ContactName.Trim();
                reservation.ContactPhone = form.ContactPhone.Trim();
                reservation.ContactEmail = form.ContactEmail.Trim();
                reservation.ReservationDateTime = when;
                reservation.PartySize = form.PartySize;
                reservation.SpecialRequests = form.SpecialRequests;

                if (!reservation.AddReservation())
                {
                    ModelState.AddModelError("", "We couldn't save your reservation. Please try again.");
                    return View(form);
                }

                // Email the rep. The reservation is already saved, so a failed email is only a warning.
                // (smtp.temple.edu only sends from the published site.)
                if (contact["RepEmail"] != DBNull.Value)
                {
                    try
                    {
                        reservation.SendNewReservationEmail(contact["RepEmail"].ToString(), contact["RepFirstName"].ToString());
                    }
                    catch (Exception)
                    {
                        ViewBag.EmailWarning = "Your reservation was saved, but we couldn't email the restaurant. They'll still see it on their dashboard.";
                    }
                }

                return View("Reserved", reservation);
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "We couldn't save your reservation right now. Please try again later.");
                return View(form);
            }
        }

        // /Restaurant/Photo/12 sends restaurant photo #12 as an image (logos, the profile photo, the gallery).
        // Came from Murach's ASP.NET Core MVC, Chapter 8 Page 283 on returning ActionResult objects (FileContentResult).
        public IActionResult Photo(int id)
        {
            try
            {
                RestaurantImage image = new RestaurantImage();
                if (image.LoadImage(id))
                {
                    return File(image.ImageData, image.ContentType);
                }
            }
            catch (Exception)
            {
                // Fall through not found.
            }
            return NotFound();
        }

        // /Restaurant/ReviewPhoto/40 sends review #40's photo as an image.
        // Came from Murach's ASP.NET Core MVC, Chapter 8 Page 283 on returning ActionResult objects (FileContentResult).
        public IActionResult ReviewPhoto(int id)
        {
            try
            {
                Review review = new Review();
                if (review.LoadImage(id))
                {
                    return File(review.ImageData, review.ImageType);
                }
            }
            catch (Exception)
            {
                // Fall through not found.
            }
            return NotFound();
        }

        private bool LoadMenuPage(string search, string zip, string openMenuID)
        {
            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            Restaurant restaurant = new Restaurant();
            DataTable mine = restaurant.GetRestaurantByRep(userID);
            if (mine.Rows.Count == 0)
            {
                return false;
            }

            restaurant.LoadByID(Convert.ToInt32(mine.Rows[0]["RestaurantID"]));
            ViewBag.RestaurantName = restaurant.Name;

            MenuItem menu = new MenuItem();
            ViewBag.MenuItems = menu.GetMenuItems(restaurant.RestaurantID);

            // The lookup boxes start with the rep's own restaurant name and ZIP
            if (search == null)
            {
                ViewBag.Search = restaurant.Name;
            }
            else
            {
                ViewBag.Search = search;
            }
            if (zip == null)
            {
                ViewBag.Zip = restaurant.Zip;
            }
            else
            {
                ViewBag.Zip = zip;
            }
            ViewBag.Sandbox = OpenMenuApi.UseSandbox;
            ViewBag.OpenMenuID = openMenuID;

            // OpenMenu lookup, only when the rep asked for it. Its own try/catch, so the rest of the page still loads.
            OpenMenuApi openMenu = new OpenMenuApi();
            try
            {
                if (search != null)
                {
                    ViewBag.Found = openMenu.FindRestaurants(search, ViewBag.Zip);
                }
                if (openMenuID != null)
                {
                    ViewBag.OpenMenu = openMenu.GetMenu(openMenuID);
                }
            }
            catch (Exception ex)
            {
                ViewBag.LookupError = "The OpenMenu lookup isn't working right now. " + ex.Message;
            }

            return true;
        }

        // Emails the customer about a confirm, change or cancel. Returns the end of the page's message.
        // The change is already saved, so a failed email is only a warning (smtp.temple.edu only sends from the published site).
        private string EmailCustomer(Reservation reservation, string whatHappened)
        {
            try
            {
                reservation.SendStatusEmail(whatHappened);
                return " We emailed " + reservation.ContactEmail + " to let them know.";
            }
            catch (Exception)
            {
                return " We couldn't email the customer, so please call them at " + reservation.ContactPhone + ".";
            }
        }

        private string CheckOpen(int restaurantID, DateTime when)
        {
            Restaurant restaurant = new Restaurant();
            restaurant.RestaurantID = restaurantID;
            DataTable hours = restaurant.GetHours();

            foreach (DataRow row in hours.Rows)
            {
                if (Convert.ToInt32(row["DayOfWeek"]) != (int)when.DayOfWeek)
                {
                    continue;
                }

                if (Convert.ToBoolean(row["IsClosed"]))
                {
                    return "The restaurant is closed on " + when.DayOfWeek + "s. Please pick another day.";
                }

                if (row["OpenTime"] != DBNull.Value && row["CloseTime"] != DBNull.Value)
                {
                    TimeSpan open = TimeSpan.Parse(row["OpenTime"].ToString());
                    TimeSpan close = TimeSpan.Parse(row["CloseTime"].ToString());
                    TimeSpan time = when.TimeOfDay;

                    bool isOpen;
                    if (close > open)
                    {
                        isOpen = time >= open && time < close;          // e.g. 11:00 AM - 10:00 PM
                    }
                    else
                    {
                        isOpen = time >= open || time < close;          // closes after midnight, e.g. 5 PM - 2 AM
                    }

                    if (!isOpen)
                    {
                        return "The restaurant is open " + restaurant.FormatHours(row) + " that day. Please pick a time in those hours.";
                    }
                }
            }
            return "";
        }
    }
}