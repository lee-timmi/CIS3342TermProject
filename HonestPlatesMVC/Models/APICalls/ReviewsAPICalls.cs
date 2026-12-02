using System.Net.Http.Headers;
using System.Text.Json;
using HonestPlatesMVC.Models.Databases;

namespace HonestPlatesMVC.Models.APICalls
{
    // Calls our Reviews Web API from server-side code (no JavaScript), as the spec requires.
    // Every method throws when the API doesn't answer OK, so the controllers' try/catch shows a friendly message.
    // Copied from RestaurantsAPICalls.cs.
    public class ReviewsAPICalls
    {
        // Our APIs are in this same project (Controllers/API), so this is the website's own address + api/Reviews/.
        // Local (F5 on HonestPlatesMVC, "http" or "https" profile; both listen on port 5218):
        private string baseUrl = "http://localhost:5218/api/Reviews/";

        // Published on cis-iis2 (folder TermProject):
        //private string baseUrl = "https://cis-iis2.temple.edu/Fall2026/CIS3342_tut54751/TermProject/api/Reviews/";

        // The API sends "reviewID"; this lets it fill ReviewID (capital letters don't matter).
        private JsonSerializerOptions jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // GET api/Reviews/Restaurant/{restaurantID}: every review for one restaurant, newest first.
        public List<ReviewDB> GetReviewsForRestaurant(int restaurantID)
        {
            HttpClient client = new HttpClient();
            HttpResponseMessage response = client.GetAsync(baseUrl + "Restaurant/" + restaurantID).Result;
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("The Reviews API answered " + (int)response.StatusCode);
            }

            string content = response.Content.ReadAsStringAsync().Result;
            return JsonSerializer.Deserialize<List<ReviewDB>>(content, jsonOptions);
        }

        // GET api/Reviews/User/{userID}: every review this user wrote, newest first.
        public List<ReviewDB> GetReviewsByUser(int userID)
        {
            HttpClient client = new HttpClient();
            HttpResponseMessage response = client.GetAsync(baseUrl + "User/" + userID).Result;
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("The Reviews API answered " + (int)response.StatusCode);
            }

            string content = response.Content.ReadAsStringAsync().Result;
            return JsonSerializer.Deserialize<List<ReviewDB>>(content, jsonOptions);
        }

        // POST api/Reviews (JSON body): adds a review, photo included. Returns the new ReviewID (0 = not added).
        // Came from Prof. Pascucci's CIS3342 site: TeamWebAPI_Example2 btnStoreTeam_Click.
        public int AddReview(ReviewDB review)
        {
            string json = JsonSerializer.Serialize(review);
            StringContent body = new StringContent(json);
            body.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            HttpClient client = new HttpClient();
            HttpResponseMessage response = client.PostAsync(baseUrl, body).Result;
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("The Reviews API answered " + (int)response.StatusCode);
            }

            string content = response.Content.ReadAsStringAsync().Result;
            return JsonSerializer.Deserialize<int>(content);
        }

        // PUT api/Reviews/{id} (JSON body): saves changes to a review. ReviewID and UserID must be set.
        // Returns true if saved.
        public bool UpdateReview(ReviewDB review)
        {
            string json = JsonSerializer.Serialize(review);
            StringContent body = new StringContent(json);
            body.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            HttpClient client = new HttpClient();
            HttpResponseMessage response = client.PutAsync(baseUrl + review.ReviewID, body).Result;
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("The Reviews API answered " + (int)response.StatusCode);
            }

            string content = response.Content.ReadAsStringAsync().Result;
            return JsonSerializer.Deserialize<bool>(content);
        }

        // PUT api/Reviews/{id}/Response (form data): saves a rep's response. Returns true if saved.
        // This is our "form data" call; the others send JSON.
        public bool SaveResponse(int reviewID, int representativeUserID, string text)
        {
            if (text == null)
            {
                text = "";
            }

            Dictionary<string, string> fields = new Dictionary<string, string>();
            fields.Add("representativeUserID", representativeUserID.ToString());
            fields.Add("responseText", text);
            FormUrlEncodedContent body = new FormUrlEncodedContent(fields);

            HttpClient client = new HttpClient();
            HttpResponseMessage response = client.PutAsync(baseUrl + reviewID + "/Response", body).Result;
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("The Reviews API answered " + (int)response.StatusCode);
            }

            string content = response.Content.ReadAsStringAsync().Result;
            return JsonSerializer.Deserialize<bool>(content);
        }

        // DELETE api/Reviews/{id}?userID=...: deletes a review if this user wrote it. Returns true if deleted.
        public bool DeleteReview(int reviewID, int userID)
        {
            HttpClient client = new HttpClient();
            HttpResponseMessage response = client.DeleteAsync(baseUrl + reviewID + "?userID=" + userID).Result;
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("The Reviews API answered " + (int)response.StatusCode);
            }

            string content = response.Content.ReadAsStringAsync().Result;
            return JsonSerializer.Deserialize<bool>(content);
        }
    }
}
