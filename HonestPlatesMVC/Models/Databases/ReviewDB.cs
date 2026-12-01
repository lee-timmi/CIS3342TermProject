using System.Data;
using Microsoft.Data.SqlClient;
using HonestPlatesMVC.Models.MachineLearning;

namespace HonestPlatesMVC.Models.Databases
{
    // Reviews. For now: listing a restaurant's reviews and loading one review's photo.
    // (Add, edit, delete, votes and responses come back with their own issues.)
    public class ReviewDB
    {
        public int ReviewID { get; set; }
        public byte[] ImageData { get; set; }
        public string ImageType { get; set; } = "";
        public int UserID { get; set; }
        public int RestaurantID { get; set; }
        public string RestaurantName { get; set; } = "";
        public string ReviewText { get; set; } = "";
        public int FoodRating { get; set; }
        public int ServiceRating { get; set; }
        public int AtmosphereRating { get; set; }
        public int PriceRating { get; set; }
        public DateTime VisitDateTime { get; set; }
        public bool HasPhoto { get; set; }
        public bool RemovePhoto { get; set; }
        public string ReviewedBy { get; set; } = "";
        public DateTime ReviewDate { get; set; }
        public int HelpfulCount { get; set; }
        public int NotHelpfulCount { get; set; }
        public string ResponseText { get; set; } = "";
        public DateTime ResponseDate { get; set; }       // DateTime.MinValue = no response yet
        public string SentimentLabel { get; set; } = "";    // "Positive", "Negative" or "" (not called Sentiment: that's the ML.NET class)

        // Turns one row from TP_GetReviews or TP_GetMyReviews into a Review.
        // The two SPs return different columns, so each optional one is checked first.
        // Same idea as Restaurant.FromCardRow.
        public static ReviewDB FromRow(DataRow row)
        {
            ReviewDB review = new ReviewDB();
            DataColumnCollection columns = row.Table.Columns;

            review.ReviewID = Convert.ToInt32(row["ReviewID"]);
            review.ReviewText = row["ReviewText"].ToString();
            review.FoodRating = Convert.ToInt32(row["FoodRating"]);
            review.ServiceRating = Convert.ToInt32(row["ServiceRating"]);
            review.PriceRating = Convert.ToInt32(row["PriceRating"]);
            review.ReviewDate = Convert.ToDateTime(row["ReviewDate"]);
            review.HasPhoto = Convert.ToInt32(row["HasPhoto"]) == 1;

            // Older Project 2 reviews can have no atmosphere rating, visit date or user
            if (row["AtmosphereRating"] != DBNull.Value)
            {
                review.AtmosphereRating = Convert.ToInt32(row["AtmosphereRating"]);
            }
            if (row["VisitDateTime"] != DBNull.Value)
            {
                review.VisitDateTime = Convert.ToDateTime(row["VisitDateTime"]);
            }
            if (row["ResponseText"] != DBNull.Value)
            {
                review.ResponseText = row["ResponseText"].ToString();
            }
            if (row["ResponseDate"] != DBNull.Value)
            {
                review.ResponseDate = Convert.ToDateTime(row["ResponseDate"]);
            }

            // Only TP_GetMyReviews has RestaurantID and RestaurantName together; TP_GetReviews has the reviewer
            if (columns.Contains("RestaurantID"))
            {
                review.RestaurantID = Convert.ToInt32(row["RestaurantID"]);
            }
            if (columns.Contains("RestaurantName"))
            {
                review.RestaurantName = row["RestaurantName"].ToString();
            }
            if (columns.Contains("UserID") && row["UserID"] != DBNull.Value)
            {
                review.UserID = Convert.ToInt32(row["UserID"]);
            }
            if (columns.Contains("FirstName"))
            {
                review.ReviewedBy = ReviewerName(row);
            }
            if (columns.Contains("HelpfulCount"))
            {
                review.HelpfulCount = Convert.ToInt32(row["HelpfulCount"]);
                review.NotHelpfulCount = Convert.ToInt32(row["NotHelpfulCount"]);
            }
            if (columns.Contains("Sentiment") && row["Sentiment"] != DBNull.Value)
            {
                review.SentimentLabel = row["Sentiment"].ToString();
            }

            return review;
        }

        // Saves a new review from this object's properties (TP_AddReview), then labels it with SaveSentiment.
        // Returns the new ReviewID, or 0 if it wasn't saved (no such user, or a rep reviewing their own restaurant).
        public int AddReview()
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_AddReview";
            cmd.Parameters.AddWithValue("@RestaurantID", RestaurantID);
            cmd.Parameters.AddWithValue("@UserID", UserID);
            cmd.Parameters.AddWithValue("@ReviewText", ReviewText);
            cmd.Parameters.AddWithValue("@FoodRating", FoodRating);
            cmd.Parameters.AddWithValue("@ServiceRating", ServiceRating);
            cmd.Parameters.AddWithValue("@AtmosphereRating", AtmosphereRating);
            cmd.Parameters.AddWithValue("@PriceRating", PriceRating);

            // SQL's DATETIME can't hold DateTime.MinValue, so "no visit date" is saved as NULL
            if (VisitDateTime == DateTime.MinValue)
            {
                cmd.Parameters.AddWithValue("@VisitDateTime", DBNull.Value);
            }
            else
            {
                cmd.Parameters.AddWithValue("@VisitDateTime", VisitDateTime);
            }

            // The photo is optional. Its type has to be set by hand: AddWithValue(DBNull) would send
            // NVARCHAR, and SQL Server won't turn NVARCHAR into VARBINARY.
            SqlParameter image = new SqlParameter("@ReviewImage", SqlDbType.VarBinary, -1);
            SqlParameter imageType = new SqlParameter("@ReviewImageType", SqlDbType.VarChar, 50);
            if (ImageData != null && ImageData.Length > 0)
            {
                image.Value = ImageData;
                imageType.Value = ImageType;
            }
            else
            {
                image.Value = DBNull.Value;
                imageType.Value = DBNull.Value;
            }
            cmd.Parameters.Add(image);
            cmd.Parameters.Add(imageType);

            int newID = Convert.ToInt32(db.ExecuteScalarFunction(cmd));

            // Label it right away so the Positive/Negative badge shows on the profile
            if (newID > 0)
            {
                ReviewID = newID;
                SaveSentiment(newID, ReviewText);
            }

            return newID;
        }

        // Saves a rep's public response to one review (TP_SaveResponse). A blank response clears it.
        // Returns false if the review isn't on this rep's restaurant.
        public bool SaveResponse(int reviewID, int representativeUserID, string responseText)
        {
            if (responseText == null)
            {
                responseText = "";
            }

            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_SaveResponse";
            cmd.Parameters.AddWithValue("@ReviewID", reviewID);
            cmd.Parameters.AddWithValue("@RepresentativeUserID", representativeUserID);
            cmd.Parameters.AddWithValue("@ResponseText", responseText.Trim());

            return db.DoUpdateUsingCmdObj(cmd) > 0;
        }

        // Adding Vote 
        public bool AddVote (int reviewID, bool helpful){
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_AddReviewVote";
            cmd.Parameters.AddWithValue("@ReviewID", reviewID);
            cmd.Parameters.AddWithValue("@Helpful", helpful);

            return db.DoUpdateUsingCmdObj(cmd) > 0;
        }


        // Every review for one restaurant, newest first (TP_GetReviews)
        public DataTable GetReviewsForRestaurant(int restaurantID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetReviews";
            cmd.Parameters.AddWithValue("@RestaurantID", restaurantID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            return ds.Tables[0];
        }

        // Every review one user wrote, newest first, with the restaurant's name (TP_GetMyReviews).
        // The userID comes from Session (who is logged in), never from the URL.
        public DataTable GetReviewsByUser(int userID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetMyReviews";
            cmd.Parameters.AddWithValue("@UserID", userID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            return ds.Tables[0];
        }

        // Loads one review for the Edit page. Returns false if it doesn't exist or this user didn't write it.
        // Came from Project 2: GetReviewForEdit.
        public bool LoadForEdit(int reviewID, int userID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetReviewForEdit";
            cmd.Parameters.AddWithValue("@ReviewID", reviewID);
            cmd.Parameters.AddWithValue("@UserID", userID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            if (ds.Tables[0].Rows.Count == 0)
            {
                return false;
            }

            DataRow row = ds.Tables[0].Rows[0];
            ReviewID = reviewID;
            UserID = userID;
            RestaurantID = Convert.ToInt32(row["RestaurantID"]);
            RestaurantName = row["RestaurantName"].ToString();
            ReviewText = row["ReviewText"].ToString();
            FoodRating = Convert.ToInt32(row["FoodRating"]);
            ServiceRating = Convert.ToInt32(row["ServiceRating"]);
            PriceRating = Convert.ToInt32(row["PriceRating"]);
            HasPhoto = Convert.ToInt32(row["HasPhoto"]) == 1;

            // For older reviews in project 2. 
            if (row["AtmosphereRating"] != DBNull.Value)
            {
                AtmosphereRating = Convert.ToInt32(row["AtmosphereRating"]);
            }
            if (row["VisitDateTime"] != DBNull.Value)
            {
                VisitDateTime = Convert.ToDateTime(row["VisitDateTime"]);
            }

            return true;
        }

        // Saves the edited review (ReviewID + UserID must be set). Returns false if nothing changed.
        public bool UpdateReview()
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_UpdateReview";
            cmd.Parameters.AddWithValue("@ReviewID", ReviewID);
            cmd.Parameters.AddWithValue("@UserID", UserID);
            cmd.Parameters.AddWithValue("@ReviewText", ReviewText);
            cmd.Parameters.AddWithValue("@FoodRating", FoodRating);
            cmd.Parameters.AddWithValue("@ServiceRating", ServiceRating);
            cmd.Parameters.AddWithValue("@AtmosphereRating", AtmosphereRating);
            cmd.Parameters.AddWithValue("@PriceRating", PriceRating);
            cmd.Parameters.AddWithValue("@VisitDateTime", VisitDateTime);
            cmd.Parameters.AddWithValue("@RemovePhoto", RemovePhoto);

            bool saved = db.DoUpdateUsingCmdObj(cmd) > 0;

            // TP_UpdateReview clears old label for the new test (ML.NET)
            if (saved)
            {
                SaveSentiment(ReviewID, ReviewText);
            }

            return saved;
        }

        // Deletes one review, only if this user wrote it. Returns false if nothing was deleted.
        public bool DeleteReview(int reviewID, int userID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_DeleteReview";
            cmd.Parameters.AddWithValue("@ReviewID", reviewID);
            cmd.Parameters.AddWithValue("@UserID", userID);

            return db.DoUpdateUsingCmdObj(cmd) > 0;
        }

        // Learning opportunity (Thimmy, Machine Learning): see Models/MachineLearning/Sentiment.cs.
        // Labels a review's text with the ML.NET model and saves the label (TP_SaveSentiment).
        public string SaveSentiment(int reviewID, string reviewText)
        {
            string label = Sentiment.Predict(reviewText);

            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_SaveSentiment";
            cmd.Parameters.AddWithValue("@ReviewID", reviewID);
            cmd.Parameters.AddWithValue("@Sentiment", label);

            db.DoUpdateUsingCmdObj(cmd);
            return label;
        }

        // Labels every review that has no sentiment yet (TP_GetReviewsWithoutSentiment). Returns how many were labeled.
        public static int LabelMissingReviews()
        {
            int count = 0;
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetReviewsWithoutSentiment";
            DataSet ds = db.GetDataSetUsingCmdObj(cmd);

            ReviewDB review = new ReviewDB();
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                int reviewID = Convert.ToInt32(row["ReviewID"]);
                string label = review.SaveSentiment(reviewID, row["ReviewText"].ToString());
                if (label != "")
                {
                    count++;
                }
            }

            return count;
        }

        // Learning opportunity (Thimmy, Machine Learning): the "% positive" line on the profile.
        // The share of labeled reviews that are Positive, as a whole number (82 = 82%).
        public static int PercentPositive(DataTable reviews)
        {
            int labeled = 0;
            int positive = 0;

            foreach (DataRow row in reviews.Rows)
            {
                if (row["Sentiment"] != DBNull.Value)
                {
                    labeled++;
                    if (row["Sentiment"].ToString() == "Positive")
                    {
                        positive++;
                    }
                }
            }

            if (labeled == 0)
            {
                return -1;
            }
            return (int)Math.Round(positive * 100.0 / labeled);
        }

        // Fill ImageData and ImageType. Return false when review has no photo
        public bool LoadImage(int reviewID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetReviewPhoto";
            cmd.Parameters.AddWithValue("@ReviewID", reviewID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            if (ds.Tables[0].Rows.Count == 0)
            {
                return false;
            }

            DataRow row = ds.Tables[0].Rows[0];
            ReviewID = reviewID;
            ImageData = (byte[])row["ReviewImage"];
            ImageType = row["ReviewImageType"].ToString();
            return true;
        }

        // Name on review. 
        public static string ReviewerName(DataRow row)
        {
            if (row["FirstName"] != DBNull.Value)
            {
                string last = row["LastName"].ToString();
                if (last.Length > 0)
                {
                    return row["FirstName"] + " " + last.Substring(0, 1) + ".";
                }
                return row["FirstName"].ToString();
            }

            if (row["ReviewerName"] != DBNull.Value && row["ReviewerName"].ToString() != "")
            {
                return row["ReviewerName"].ToString();
            }

            return "Anonymous";
        }

    }
}
