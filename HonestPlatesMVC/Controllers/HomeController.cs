using Microsoft.AspNetCore.Mvc;

using System.Data;
using HonestPlatesMVC.Models.Databases;
using HonestPlatesMVC.Models.Objects;
using HonestPlatesMVC.Models.APICalls;

namespace HonestPlatesMVC.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        LoadSearchLists();
        LoadTopRated();
        LoadHistory();
        return View();
    }

    public IActionResult Search(List<string> cuisines, string location, string state, string city)
    {
        if (cuisines == null)
        {
            cuisines = new List<string>();
        }

        if (location == null)
        {
            location = "";
        }

        if (location == "")
        {
            if (city != null && city != "")
            {
                location = city;
            }
            else if (state != null && state != "")
            {
                location = "|" + state;
            }
        }

        string searchCity = "";
        string searchState = "";
        if (location != "")
        {
            string[] parts = location.Split('|');
            if (parts.Length == 2)
            {
                searchCity = parts[0];
                searchState = parts[1];
            }
        }

        // Keep what the user picked, so the form doesn't reset
        ViewBag.SelectedCuisines = cuisines;
        ViewBag.SelectedLocation = location;
        LoadSearchLists();
        LoadHistory();

        if (cuisines.Count == 0 && searchCity == "" && searchState == "")
        {
            ViewBag.Error = "Please pick at least one cuisine or a location.";
            return View("Index");
        }

        try
        {
            // The search runs through our Restaurants Web API (GET api/Restaurants/Search).
            RestaurantsAPICalls api = new RestaurantsAPICalls();
            List<RestaurantDB> results = api.Search(string.Join(",", cuisines), searchCity, searchState);

            if (results.Count == 0)
            {
                ViewBag.Error = "No restaurants found. Try different filters.";
            }
            else
            {
                ViewBag.Results = results;
            }
        }
        catch (Exception)
        {
            ViewBag.Error = "The search isn't working right now. Please try again later.";
        }

        return View("Index");
    }

    // Fills the cuisine checkboxes and the city/state dropdowns
    private void LoadSearchLists()
    {
        try
        {
            RestaurantSearchDB search = new RestaurantSearchDB();
            ViewBag.Cuisines = search.GetCuisines();
            ViewBag.Locations = search.GetLocations();
        }
        catch (Exception)
        {
            ViewBag.Cuisines = new List<String>();
            ViewBag.Locations = new DataTable();
            ViewBag.Error = "Unable to load the search options. Please try again later.";
        }
    }

    private void LoadTopRated()
    {
        try
        {
            RestaurantSearchDB search = new RestaurantSearchDB();

            DataTable topRated = search.GetTopRated("Philadelphia", "PA", 6);
            List<RestaurantDB> cards = new List<RestaurantDB>();
            foreach (DataRow row in topRated.Rows)
            {
                cards.Add(RestaurantDB.FromCardRow(row));
            }
            ViewBag.TopRated = cards;
        }
        catch (Exception)
        {

        }
    }

    private void LoadHistory()
    {
        if (HttpContext.Session.GetInt32("UserID") == null)
        {
            return;
        }

        try
        {
            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            UserHistoryDB history = UserHistoryDB.Load(userID);

            // Restaurants deleted since the visit are taken out of "Recently viewed" and the list is saved again
            if (history.RemoveDeletedRestaurants())
            {
                history.Save(userID);
            }
            ViewBag.History = history;
        }
        catch (Exception)
        {
            // No history section if it can't load; the rest of the page still works
        }
    }

    // The page shown when something unexpected goes wrong (set up in Program.cs). Never cached.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ErrorViewModel model = new ErrorViewModel();
        model.RequestId = HttpContext.TraceIdentifier;
        return View(model);
    }

    // Saves the current search to the user's history (serialization), then goes back to the same results.
    [HttpPost]
    public IActionResult SaveSearch(List<string> cuisines, string location)
    {
        if (HttpContext.Session.GetInt32("UserID") == null)
        {
            TempData["Message"] = "Log in to save searches.";
            return RedirectToAction("Login", "Account");
        }
        if (cuisines == null) cuisines = new List<string>();
        if (location == null) location = "";

        try
        {
            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            UserHistoryDB history = UserHistoryDB.Load(userID);
            string error = history.AddSearch(cuisines, location);

            if (error == "")
            {
                history.Save(userID);
                TempData["SaveSearchMessage"] = "Search saved. You'll find it on the home page.";
            }
            else
            {
                TempData["SaveSearchMessage"] = error;
            }
        }
        catch (Exception)
        {
            TempData["SaveSearchMessage"] = "We couldn't save your search right now. Please try again later.";
        } 
        
        // Back to the same results
        SavedSearch current = new SavedSearch();
        current.Cuisines = cuisines;
        current.Location = location;
        return Redirect(Url.Action("Search") + current.QueryString());
    }

    // Removes one saved search (by its position in the list), then back to the home page.
    [HttpPost]
    public IActionResult RemoveSearch(int index)
    {
        if (HttpContext.Session.GetInt32("UserID") == null)
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            int userID = Convert.ToInt32(HttpContext.Session.GetInt32("UserID"));
            UserHistoryDB history = UserHistoryDB.Load(userID);
            if (history.RemoveSearch(index))
            {
                history.Save(userID);
                TempData["HistoryMessage"] = "Saved search removed.";
            }
            else
            {
                TempData["HistoryMessage"] = "That saved search doesn't exist anymore.";
            }
        }
        catch (Exception)
        {
            TempData["HistoryMessage"] = "We couldn't remove that search right now. Please try again later.";
        }

        return RedirectToAction("Index");
    }
}
