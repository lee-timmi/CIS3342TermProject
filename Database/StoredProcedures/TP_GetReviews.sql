-- Every review for one restaurant, newest first, with ratings, votes, the rep's response and the sentiment label.
CREATE PROCEDURE TP_GetReviews
    @RestaurantID INT
AS
BEGIN
    SELECT v.ReviewID, v.UserID, u.FirstName, u.LastName,
           v.ReviewerName,
           v.ReviewText, v.FoodRating, v.ServiceRating, v.AtmosphereRating, v.PriceRating,
           v.ReviewDate, v.VisitDateTime, v.HelpfulCount, v.NotHelpfulCount,
           CASE WHEN v.ReviewImage IS NULL THEN 0 ELSE 1 END AS HasPhoto,
           v.ResponseText, v.ResponseDate,
           v.Sentiment
    FROM TP_Reviews v
    LEFT JOIN TP_UserTable u ON u.UserID = v.UserID
    WHERE v.RestaurantID = @RestaurantID
    ORDER BY v.ReviewDate DESC;
END;
GO
