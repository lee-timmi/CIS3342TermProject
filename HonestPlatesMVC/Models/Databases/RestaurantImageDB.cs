using System.Data;
using Microsoft.Data.SqlClient;

namespace HonestPlatesMVC.Models.Databases
{
    // Restaurant photos (Logo, Profile, Gallery).
    // Photo Manager will handle the upload/deleting
    public class RestaurantImageDB
    {
        public const int MaxImageBytes = 1048576; // 1 MB

        public int ImageID { get; set; }
        public byte[] ImageData { get; set; }
        public string ContentType { get; set; } = "";

        // Restaurant photo (imageid, caption, imagecategory)
        public DataTable GetImagesForRestaurant(int restaurantID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetPhotos";
            cmd.Parameters.AddWithValue("@RestaurantID", restaurantID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            return ds.Tables[0];
        }

        // Image ID of first image of one kind ("logo" or "profile"), 0 if none.
        public int FindImageID(DataTable photos, string category)
        {
            foreach (DataRow row in photos.Rows)
            {
                if (row["ImageCategory"].ToString() == category)
                {
                    return Convert.ToInt32(row["ImageID"]);
                }
            }
            return 0;
        }

        // Fills ImageData and ContentType. Return false if no photo has the correct id
        public bool LoadImage(int imageID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_GetPhoto";
            cmd.Parameters.AddWithValue("@ImageID", imageID);

            DataSet ds = db.GetDataSetUsingCmdObj(cmd);
            if (ds.Tables[0].Rows.Count == 0)
            {
                return false;
            }
            DataRow row = ds.Tables[0].Rows[0];
            ImageID = imageID;
            ImageData = (byte[])row["ImageData"];
            ContentType = row["ImageContentType"].ToString();
            return true;
        }

        // Saves one photo (TP_AddRestaurantPhoto). A new Logo or Profile photo replaces the old one;
        // Gallery photos add up. A blank caption is saved as NULL. Returns true if it saved.
        public bool AddPhoto(int restaurantID, byte[] imageData, string contentType, string caption, string category)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_AddRestaurantPhoto";
            cmd.Parameters.AddWithValue("@RestaurantID", restaurantID);

            // VARBINARY has to be set by hand (AddWithValue can guess the wrong type)
            SqlParameter image = new SqlParameter("@ImageData", SqlDbType.VarBinary, -1);
            image.Value = imageData;
            cmd.Parameters.Add(image);

            cmd.Parameters.AddWithValue("@ImageContentType", contentType);
            if (caption == null || caption.Trim() == "")
            {
                cmd.Parameters.AddWithValue("@Caption", DBNull.Value);
            }
            else
            {
                cmd.Parameters.AddWithValue("@Caption", caption.Trim());
            }
            cmd.Parameters.AddWithValue("@ImageCategory", category);

            return db.DoUpdateUsingCmdObj(cmd) > 0;
        }

        // Deletes one photo, only if it's this restaurant's and this rep owns the restaurant.
        // Returns false if nothing was deleted.
        public bool DeletePhoto(int imageID, int restaurantID, int representativeUserID)
        {
            DBConnect db = new DBConnect();
            SqlCommand cmd = new SqlCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = "TP_DeleteRestaurantPhoto";
            cmd.Parameters.AddWithValue("@ImageID", imageID);
            cmd.Parameters.AddWithValue("@RestaurantID", restaurantID);
            cmd.Parameters.AddWithValue("@RepresentativeUserID", representativeUserID);

            return db.DoUpdateUsingCmdObj(cmd) > 0;
        }
    }
}
