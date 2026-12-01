using Microsoft.AspNetCore.Mvc;
using System.Data;
using HonestPlatesMVC.Models.Databases;
using HonestPlatesMVC.Models.Forms;

namespace HonestPlatesMVC.Controllers
{
    /*
       Reservations, in their own controller (views in Views/Reservation):
         Reserve (GET/POST) + Reserved: anyone books a table at a restaurant.
         Reservations + ConfirmReservation / ChangeReservation / CancelReservation: the rep manages their bookings.
       Moved out of RestaurantController so each controller has one job.
       Came from Murach's ASP.NET Core MVC, Chapter 1 Page 24 on coding by convention (Views/Reservation holds this controller's views).
    */
    public class ReservationController : Controller
    {
        /*
           Rep-only pages call this first (the same check as RestaurantController). It returns null when a
           Representative is logged in; otherwise it returns where to send the user.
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

        // GET/POST for Reservation
        [HttpGet]
        public IActionResult Reserve(int id)
        {
            try
            {
                ReservationDB reservation = new ReservationDB();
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

                ReservationDB reservation = new ReservationDB();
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
                RestaurantDB restaurant = new RestaurantDB();
                DataTable mine = restaurant.GetRestaurantByRep(userID);
                if (mine.Rows.Count == 0)
                {
                    TempData["Message"] = "Add your restaurant first, then you can manage its reservations.";
                    return RedirectToAction("Dashboard", "Account");
                }

                ViewBag.RestaurantID = Convert.ToInt32(mine.Rows[0]["RestaurantID"]);
                ViewBag.RestaurantName = mine.Rows[0]["RestaurantName"].ToString();

                ReservationDB reservation = new ReservationDB();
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
                ReservationDB reservation = new ReservationDB();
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

            return RedirectToAction("Reservations", "Reservation", null, "reservation" + id);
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
                ReservationDB reservation = new ReservationDB();
                if (!reservation.LoadForRep(id, userID))
                {
                    TempData["Message"] = "We couldn't find that reservation on your restaurant.";
                    return RedirectToAction("Reservations");
                }
                if (reservation.Status == "Cancelled")
                {
                    TempData["Message"] = "That reservation was cancelled, so it can't be changed.";
                    return RedirectToAction("Reservations", "Reservation", null, "reservation" + id);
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

            return RedirectToAction("Reservations", "Reservation", null, "reservation" + id);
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
                ReservationDB reservation = new ReservationDB();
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

            return RedirectToAction("Reservations", "Reservation", null, "reservation" + id);
        }

        // Emails the customer about a confirm, change or cancel. Returns the end of the page's message.
        // The change is already saved, so a failed email is only a warning (smtp.temple.edu only sends from the published site).
        private string EmailCustomer(ReservationDB reservation, string whatHappened)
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
            RestaurantDB restaurant = new RestaurantDB();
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
