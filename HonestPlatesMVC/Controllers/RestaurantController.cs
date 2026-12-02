using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using HonestPlatesMVC.Models.Databases;
using HonestPlatesMVC.Models.Forms;
using HonestPlatesMVC.Models.Objects;
using HonestPlatesMVC.Models.Tools;
using HonestPlatesMVC.Models.APICalls;

namespace HonestPlatesMVC.Controllers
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
                RestaurantDB restaurant = new RestaurantDB();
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
                    RestaurantImageDB images = new RestaurantImageDB();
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
                RestaurantDB restaurant = new RestaurantDB();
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
                RestaurantsAPICalls api = new RestaurantsAPICalls();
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
                    RestaurantDB added = api.AddRestaurant(restaurant);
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
                RestaurantDB restaurant = new RestaurantDB();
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
                RestaurantImageDB image = new RestaurantImageDB();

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
                RestaurantDB restaurant = new RestaurantDB();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count > 0)
                {
                    int restaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);

                    // DELETE api/Restaurants/{id}/Photos/{imageID}: false if it isn't this rep's photo
                    RestaurantsAPICalls api = new RestaurantsAPICalls();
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
                    RestaurantDB restaurant = new RestaurantDB();
                    DataTable mine = restaurant.GetRestaurantByRep(userID);
                    int restaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);

                    MenuItemDB item = new MenuItemDB();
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

                RestaurantDB restaurant = new RestaurantDB();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count == 0)
                {
                    return RedirectToAction("Manage");
                }

                MenuItemDB item = new MenuItemDB();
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
                MenuItemDB item = new MenuItemDB();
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
            List<ReviewDB> reviews = new List<ReviewDB>();

            try
            {
                RestaurantDB restaurant = new RestaurantDB();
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
                ReviewsAPICalls api = new ReviewsAPICalls();
                reviews = api.GetReviewsForRestaurant(restaurantID);

                int needsResponse = 0;
                foreach (ReviewDB review in reviews)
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
                    ReviewsAPICalls api = new ReviewsAPICalls();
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

        // Restaurant Profile 5 represents "Restaurant #5"
        public IActionResult Profile(int id)
        {
            // Missing or non-number IDs arrives as 0
            if (id <= 0)
            {
                ViewBag.Error = "That restaurant link is invalid. Please search again.";
                return View();
            }

            RestaurantDB restaurant = null;
            try
            {
                // The restaurant's details come from our Restaurants Web API (GET api/Restaurants/{id}).
                RestaurantsAPICalls api = new RestaurantsAPICalls();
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
                    UserHistoryDB.RecordView(userID, id, restaurant.Name);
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
                ReviewDB review = new ReviewDB();
                ViewBag.Reviews = review.GetReviewsForRestaurant(id);
            }
            catch (Exception)
            {
                ViewBag.ReviewsError = "Unable to load reviews right now. Please try again later.";
            }

            // Learning opportunity (Tri, Rating Trend Chart): monthly averages drawn as a chart in C# with ScottPlot.
            // Separate try, so if the chart fails the rest of the profile still shows.
            try
            {
                DataTable months = RatingDB.GetMonthlyRatings(id);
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
                MenuItemDB menu = new MenuItemDB();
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
                RestaurantImageDB images = new RestaurantImageDB();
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

        // /Restaurant/Photo/12 sends restaurant photo #12 as an image (logos, the profile photo, the gallery).
        // Came from Murach's ASP.NET Core MVC, Chapter 8 Page 283 on returning ActionResult objects (FileContentResult).
        public IActionResult Photo(int id)
        {
            try
            {
                RestaurantImageDB image = new RestaurantImageDB();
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
                ReviewDB review = new ReviewDB();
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
            RestaurantDB restaurant = new RestaurantDB();
            DataTable mine = restaurant.GetRestaurantByRep(userID);
            if (mine.Rows.Count == 0)
            {
                return false;
            }

            restaurant.LoadByID(Convert.ToInt32(mine.Rows[0]["RestaurantID"]));
            ViewBag.RestaurantName = restaurant.Name;

            MenuItemDB menu = new MenuItemDB();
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
            ViewBag.Sandbox = OpenMenuAPICalls.UseSandbox;
            ViewBag.OpenMenuID = openMenuID;

            // OpenMenu lookup, only when the rep asked for it. Its own try/catch, so the rest of the page still loads.
            OpenMenuAPICalls openMenu = new OpenMenuAPICalls();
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
    }
}
