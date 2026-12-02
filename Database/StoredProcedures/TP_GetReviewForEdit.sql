-- Only returns the review if this user wrote it.
CREATE PROCEDURE TP_GetReviewForEdit
    @ReviewID INT,
    @UserID INT
AS
BEGIN
    SELECT v.ReviewID, v.RestaurantID, r.RestaurantName, v.ReviewText,
           v.FoodRating, v.ServiceRating, v.AtmosphereRating, v.PriceRating, v.VisitDateTime,
           CASE WHEN v.ReviewImage IS NULL THEN 0 ELSE 1 END AS HasPhoto
    FROM TP_Reviews v
    JOIN TP_Restaurants r ON r.RestaurantID = v.RestaurantID
    WHERE v.ReviewID = @ReviewID AND v.UserID = @UserID;
END;
GO
