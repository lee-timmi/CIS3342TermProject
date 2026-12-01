using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace HonestPlatesMVC.Models.Databases
{
    // A half-written review, so a reviewer can finish it later (our serialization requirement).
    // The whole object is serialized to JSON text and stored in TP_ReviewDrafts (one row per user per restaurant),
    // then deserialized back into the Write a review form. The photo isn't saved with a draft.
    // Same idea as UserHistory.
    public class ReviewDraftDB
    {
        public int RestaurantID { get; set; }
        public int FoodRating { get; set; }          // 0 = not picked yet
        public int ServiceRating { get; set; }
        public int AtmosphereRating { get; set; }
        public int PriceRating { get; set; }
        public string ReviewText { get; set; } = "";
        public string VisitDate { get; set; } = "";  // "yyyy-MM-ddTHH:mm", like the form's date-and-time box
        public DateTime SavedDate { get; set; }

        // Loads (deserializes) a user's draft for one restaurant. Returns null if there's no draft,
        // or if its JSON can't be read (a broken draft never crashes the page).
        public static ReviewDraftDB Load(int userID, int restaurantID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetReviewDraft";
            cmd.Parameters.AddWithValue("@UserID", userID);
            cmd.Parameters.AddWithValue("@RestaurantID", restaurantID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            if (ds.Tables[0].Rows.Count == 0)
            {
                return null;
            }

            string json = ds.Tables[0].Rows[0]["DraftJson"].ToString();
            try
            {
                ReviewDraftDB draft = JsonSerializer.Deserialize<ReviewDraftDB>(json);
                if (draft == null)
                {
                    return null;
                }
                if (draft.ReviewText == null)
                {
                    draft.ReviewText = "";
                }
                if (draft.VisitDate == null)
                {
                    draft.VisitDate = "";
                }
                draft.SavedDate = Convert.ToDateTime(ds.Tables[0].Rows[0]["SavedDate"]);
                return draft;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // Saves (serializes) this whole draft as JSON text (TP_SaveReviewDraft): updates it if one exists, otherwise adds it.
        // Returns true if it saved.
        public bool Save(int userID)
        {
            SavedDate = DateTime.Now;
            string json = JsonSerializer.Serialize(this);

            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_SaveReviewDraft";
            cmd.Parameters.AddWithValue("@UserID", userID);
            cmd.Parameters.AddWithValue("@RestaurantID", RestaurantID);
            cmd.Parameters.AddWithValue("@DraftJson", json);

            return db.DoUpdateUsingCmdObj(cmd) > 0;
        }

        // Removes a user's draft for one restaurant (TP_DeleteReviewDraft).
        public static void Delete(int userID, int restaurantID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_DeleteReviewDraft";
            cmd.Parameters.AddWithValue("@UserID", userID);
            cmd.Parameters.AddWithValue("@RestaurantID", restaurantID);

            db.DoUpdateUsingCmdObj(cmd);
        }
    }
}
