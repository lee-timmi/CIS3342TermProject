using HonestPlatesMVC.Models.Databases;
using Microsoft.AspNetCore.Http;

namespace HonestPlatesMVC.Models.Tools
{
    // Checks for an uploaded photo, shared by Write a review (ReviewForm) and the Photo manager,
    // so the rules are written once: under 1 MB, and a .jpg, .png or .gif.
    public class PhotoFile
    {
        // "" when the file is fine; otherwise why it can't be used (e.g. "it's over 1 MB").
        public static string Problem(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return "the file is empty";
            }
            if (file.Length > RestaurantImageDB.MaxImageBytes)
            {
                return "it's over 1 MB";
            }

            // The file name's extension (same check as Project 2's Validation.IsImageFile).
            // A name with no "." gets no extension, so it fails instead of crashing.
            string extension = "";
            if (file.FileName.LastIndexOf(".") >= 0)
            {
                extension = file.FileName.Substring(file.FileName.LastIndexOf(".")).ToLower();
            }

            string type = file.ContentType.ToLower();
            if ((extension != ".jpg" && extension != ".jpeg" && extension != ".png" && extension != ".gif") ||
                (type != "image/jpeg" && type != "image/png" && type != "image/gif"))
            {
                return "it isn't a .jpg, .png or .gif";
            }
            return "";
        }

        // The file as bytes for the database.
        public static byte[] ToBytes(IFormFile file)
        {
            MemoryStream stream = new MemoryStream();
            file.CopyTo(stream);
            return stream.ToArray();
        }
    }
}
