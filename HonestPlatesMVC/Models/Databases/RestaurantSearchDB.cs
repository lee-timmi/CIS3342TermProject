using System.Data;
using Microsoft.Data.SqlClient;

namespace HonestPlatesMVC.Models.Databases
{
    // Search form logic: fills the cuisine checkboxes and the city/state dropdowns,
    // and runs the search. Every database call goes through a TP_ stored procedure.
    public class RestaurantSearchDB
    {
        public List<string> GetCuisines()
        {
            return GetList("TP_GetCuisines", "RestaurantCuisine");
        }

        public DataTable GetLocations()
        {
            DBConnect objDB = new DBConnect();
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_GetLocations";

            DataSet ds = objDB.GetDataSetUsingCmdObj(objCommand);
            return ds.Tables[0];
        }

        // Runs a procedure that returns one column, and puts each value in a list
        private List<string> GetList(string procedureName, string columnName)
        {
            DBConnect objDB = new DBConnect();
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = procedureName;

            DataSet ds = objDB.GetDataSetUsingCmdObj(objCommand);

            List<string> values = new List<string>();
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                values.Add(row[columnName].ToString());
            }
            return values;
        }

        // cuisines is a comma list like "Italian,Greek"; an empty value means "any"
        public DataTable Search(string cuisines, string city, string state)
        {
            DBConnect objDB = new DBConnect();
            SqlCommand objCommand = new SqlCommand();
            objCommand.CommandType = CommandType.StoredProcedure;
            objCommand.CommandText = "TP_SearchRestaurants";
            objCommand.Parameters.AddWithValue("@Cuisines", cuisines);
            objCommand.Parameters.AddWithValue("@City", city);
            objCommand.Parameters.AddWithValue("@State", state);

            DataSet ds = objDB.GetDataSetUsingCmdObj(objCommand);
            return ds.Tables[0];
        }

        // Adds a "RatingText" column to the search results, e.g. "★ 4.2 overall · Food 4.5 · Service 4.0 · $$",
        // or "No reviews yet". One database call for all the restaurants found.
        // Came from Project 2 (ASP.NET 4.6 book, scanned, no page): AddCardColumns + the Rating class.
        public void AddRatings(DataTable results)
        {
            results.Columns.Add("RatingText");
            if (results.Rows.Count == 0)
            {
                return;
            }

            // IDs the search found, as "3,7,12"
            List<string> ids = new List<String>();
            foreach (DataRow row in results.Rows)
            {
                ids.Add(row["RestaurantID"].ToString());
            }

            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetSearchRatings";
            cmd.Parameters.AddWithValue("@RestaurantIDs", string.Join(",", ids));
            DataSet ds = db.GetDataSetUsingCmdObj(cmd);

            // Match each result to it's ratings row by ID
            foreach (DataRow result in results.Rows)
            {
                result["RatingText"] = "No reviews yet.";
                foreach (DataRow ratingRow in ds.Tables[0].Rows)
                {
                    if (ratingRow["RestaurantID"].ToString() == result["RestaurantID"].ToString())
                    {
                        RatingDB rating = new RatingDB(ratingRow);
                        result["RatingText"] = rating.SummaryText();
                        break;
                    }
                }
            }
        }

        // The best-rated restaurants in a city, with a "RatingText" column like the search results have.
        // Came from Project 2: Restaurant.GetTopRated + AddCardColumns.
        public DataTable GetTopRated (string city, string state, int count)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetTopRated";
            cmd.Parameters.AddWithValue("@City", city);
            cmd.Parameters.AddWithValue("@State", state);
            cmd.Parameters.AddWithValue("@Count", count);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            DataTable topRated = ds.Tables[0];

            // Averages are there, this just adds in that column.
            topRated.Columns.Add("RatingText");
            foreach (DataRow row in topRated.Rows)
            {
                RatingDB rating = new RatingDB(row);
                row["RatingText"] = rating.SummaryText();
            }
            return topRated;
        }
    }
}
