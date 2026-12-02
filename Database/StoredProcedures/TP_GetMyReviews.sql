-- Every review one user wrote, newest first, with the restaurant's name.
CREATE PROCEDURE TP_GetMyReviews
    @UserID INT
AS
BEGIN
    SELECT v.ReviewID, v.RestaurantID, r.RestaurantName, v.ReviewText,
           v.FoodRating, v.ServiceRating, v.AtmosphereRating, v.PriceRating,
           v.VisitDateTime, v.ReviewDate, v.ResponseText, v.ResponseDate,
           CASE WHEN v.ReviewImage IS NULL THEN 0 ELSE 1 END AS HasPhoto
    FROM TP_Reviews v
    JOIN TP_Restaurants r ON r.RestaurantID = v.RestaurantID
    WHERE v.UserID = @UserID
    ORDER BY v.ReviewDate DESC;
END;
GO
