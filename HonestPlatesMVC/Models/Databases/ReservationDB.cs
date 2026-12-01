using System.Data;
using System.Net;
using Microsoft.Data.SqlClient;
using HonestPlatesMVC.Models.Tools;

namespace HonestPlatesMVC.Models.Databases
{
    // One table reservation (TP_Reservations). Anyone can make one; the restaurant's rep is emailed about it.
    public class ReservationDB
    {
        // The "From" address on every email (Temple's mail server needs a temple.edu sender)
        public const string SiteEmail = "tut54751@temple.edu";

        public int ReservationID { get; set; }
        public int RestaurantID { get; set; }
        public string RestaurantName { get; set; } = "";
        public int UserID { get; set; }                  // 0 = visitor without an account
        public string ContactName { get; set; } = "";
        public string ContactPhone { get; set; } = "";
        public string ContactEmail { get; set; } = "";
        public DateTime ReservationDateTime { get; set; }
        public int PartySize { get; set; }
        public string SpecialRequests { get; set; } = "";
        public string Status { get; set; } = "Pending";

        // Saves a new reservation (TP_AddReservation). Sets ReservationID; returns false if it wasn't saved.
        public bool AddReservation()
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_AddReservation";
            cmd.Parameters.AddWithValue("@RestaurantID", RestaurantID);

            if (UserID == 0)
                cmd.Parameters.AddWithValue("@UserID", DBNull.Value);
            else
                cmd.Parameters.AddWithValue("@UserID", UserID);

            cmd.Parameters.AddWithValue("@ContactName", ContactName);
            cmd.Parameters.AddWithValue("@ContactPhone", ContactPhone);
            cmd.Parameters.AddWithValue("@ContactEmail", ContactEmail);
            cmd.Parameters.AddWithValue("@ReservationDateTime", ReservationDateTime);
            cmd.Parameters.AddWithValue("@PartySize", PartySize);

            if (SpecialRequests == null || SpecialRequests.Trim() == "")
                cmd.Parameters.AddWithValue("@SpecialRequests", DBNull.Value);
            else
                cmd.Parameters.AddWithValue("@SpecialRequests", SpecialRequests.Trim());

            ReservationID = Convert.ToInt32(db.ExecuteScalarFunction(cmd));
            return ReservationID > 0;
        }

        // The restaurant's name + its rep's first name and email (TP_GetRestaurantContact). null = no such restaurant.
        public DataRow GetRestaurantContact(int restaurantID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetRestaurantContact";
            cmd.Parameters.AddWithValue("@RestaurantID", restaurantID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            if (ds.Tables[0].Rows.Count == 0)
            {
                return null;
            }
            return ds.Tables[0].Rows[0];
        }

        // Emails the rep about this new reservation. Throws if the email can't be sent.
        public void SendNewReservationEmail(string repEmail, string repFirstName)
        {
            string body = "<p>Hi " + Encode(repFirstName) + ",</p>"
                + "<p>You have a new reservation request at <b>" + Encode(RestaurantName) + "</b>:</p>"
                + DetailsHtml()
                + "<p>Log in to Honest Plates and open <b>Reservations</b> on your dashboard to confirm or change it.</p>";

            Email objEmail = new Email();
            objEmail.SendMail(repEmail, SiteEmail, "New reservation: " + ContactName + ", party of " + PartySize, body);
        }

        // ---- Managing reservations (the rep's Reservations page) ----

        // Every reservation for the rep's restaurant, upcoming first (TP_GetReservations).
        public DataTable GetReservations(int representativeUserID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetReservations";
            cmd.Parameters.AddWithValue("@RepresentativeUserID", representativeUserID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            return ds.Tables[0];
        }

        // Fills this object with one reservation (TP_GetReservation), so it can be changed and emailed.
        // Returns false if it doesn't exist or isn't on this rep's restaurant.
        public bool LoadForRep(int reservationID, int representativeUserID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetReservation";
            cmd.Parameters.AddWithValue("@ReservationID", reservationID);
            cmd.Parameters.AddWithValue("@RepresentativeUserID", representativeUserID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            if (ds.Tables[0].Rows.Count == 0)
            {
                return false;
            }

            DataRow row = ds.Tables[0].Rows[0];
            ReservationID = reservationID;
            RestaurantID = Convert.ToInt32(row["RestaurantID"]);
            RestaurantName = row["RestaurantName"].ToString();
            ContactName = row["ContactName"].ToString();
            ContactPhone = row["ContactPhone"].ToString();
            ContactEmail = row["ContactEmail"].ToString();
            ReservationDateTime = Convert.ToDateTime(row["ReservationDateTime"]);
            PartySize = Convert.ToInt32(row["PartySize"]);
            Status = row["Status"].ToString();

            // A visitor without an account has no UserID; a reservation with no requests has none
            if (row["UserID"] != DBNull.Value)
            {
                UserID = Convert.ToInt32(row["UserID"]);
            }
            if (row["SpecialRequests"] != DBNull.Value)
            {
                SpecialRequests = row["SpecialRequests"].ToString();
            }

            return true;
        }

        // Saves this object's ReservationDateTime, PartySize and Status (TP_UpdateReservation).
        // Returns false if it isn't on this rep's restaurant.
        public bool UpdateReservation(int representativeUserID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_UpdateReservation";
            cmd.Parameters.AddWithValue("@ReservationID", ReservationID);
            cmd.Parameters.AddWithValue("@RepresentativeUserID", representativeUserID);
            cmd.Parameters.AddWithValue("@ReservationDateTime", ReservationDateTime);
            cmd.Parameters.AddWithValue("@PartySize", PartySize);
            cmd.Parameters.AddWithValue("@Status", Status);

            return db.DoUpdateUsingCmdObj(cmd) > 0;
        }

        // Sets one reservation to Cancelled (TP_CancelReservation); the row is kept.
        // Returns false if it isn't on this rep's restaurant.
        public bool CancelReservation(int reservationID, int representativeUserID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_CancelReservation";
            cmd.Parameters.AddWithValue("@ReservationID", reservationID);
            cmd.Parameters.AddWithValue("@RepresentativeUserID", representativeUserID);

            bool cancelled = db.DoUpdateUsingCmdObj(cmd) > 0;
            if (cancelled)
            {
                Status = "Cancelled";
            }
            return cancelled;
        }

        // Emails the customer (ContactEmail) that their reservation was "confirmed", "changed" or "cancelled".
        // Copied from SendNewReservationEmail. Throws if the email can't be sent (only works on the published site).
        public void SendStatusEmail(string whatHappened)
        {
            string intro;
            if (whatHappened == "confirmed")
            {
                intro = "<p>Good news! <b>" + Encode(RestaurantName) + "</b> confirmed your reservation. We'll see you then:</p>";
            }
            else if (whatHappened == "changed")
            {
                intro = "<p><b>" + Encode(RestaurantName) + "</b> changed your reservation. Here are the new details:</p>";
            }
            else
            {
                intro = "<p>Sorry, <b>" + Encode(RestaurantName) + "</b> had to cancel your reservation:</p>";
            }

            string body = "<p>Hi " + Encode(ContactName) + ",</p>"
                + intro
                + DetailsHtml()
                + "<p>If you have questions, please call the restaurant.</p>"
                + "<p>Thanks for using Honest Plates!</p>";

            Email objEmail = new Email();
            objEmail.SendMail(ContactEmail, SiteEmail, "Your reservation at " + RestaurantName + " was " + whatHappened, body);
        }

        // The reservation details as an HTML list
        private string DetailsHtml()
        {
            string requests = SpecialRequests;
            if (requests == null || requests.Trim() == "")
            {
                requests = "(none)";
            }

            return "<ul>"
                + "<li><b>Name:</b> " + Encode(ContactName) + "</li>"
                + "<li><b>Phone:</b> " + Encode(ContactPhone) + "</li>"
                + "<li><b>Email:</b> " + Encode(ContactEmail) + "</li>"
                + "<li><b>Date &amp; time:</b> " + ReservationDateTime.ToString("dddd, MMMM d, yyyy 'at' h:mm tt") + "</li>"
                + "<li><b>Party size:</b> " + PartySize + "</li>"
                + "<li><b>Special requests:</b> " + Encode(requests) + "</li>"
                + "<li><b>Status:</b> " + Encode(Status) + "</li>"
                + "</ul>";
        }

        // Text typed by visitors is HTML-encoded before it goes into an HTML email
        private string Encode(string text)
        {
            return WebUtility.HtmlEncode(text);
        }
    }
}
