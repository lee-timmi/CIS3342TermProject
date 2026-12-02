-- Saves a new review and returns the new ReviewID (SELECT, so ExecuteScalarFunction can read it).
-- ReviewerName is filled in as "First L." from TP_UserTable.
-- Returns 0 if nothing was saved: the user doesn't exist, or a rep is reviewing their own restaurant.
-- Came from Project 2: AddReview.
CREATE PROCEDURE TP_AddReview
    @RestaurantID INT,
    @UserID INT,
    @ReviewText VARCHAR(MAX),
    @FoodRating INT,
    @ServiceRating INT,
    @AtmosphereRating INT,
    @PriceRating INT,
    @VisitDateTime DATETIME,
    @ReviewImage VARBINARY(MAX),
    @ReviewImageType VARCHAR(50)
AS
BEGIN
    INSERT INTO TP_Reviews (RestaurantID, UserID, ReviewerName, ReviewText, FoodRating, ServiceRating,
        AtmosphereRating, PriceRating, VisitDateTime, ReviewImage, ReviewImageType, ReviewDate)
    SELECT @RestaurantID, @UserID, u.FirstName + ' ' + LEFT(u.LastName, 1) + '.', @ReviewText,
        @FoodRating, @ServiceRating, @AtmosphereRating, @PriceRating, @VisitDateTime,
        @ReviewImage, @ReviewImageType, GETDATE()
    FROM TP_UserTable u
    WHERE u.UserID = @UserID
      AND NOT EXISTS (SELECT 1 FROM TP_Restaurants r
                      WHERE r.RestaurantID = @RestaurantID
                        AND r.RepresentativeUserID = @UserID);

    IF @@ROWCOUNT = 0
        SELECT 0 AS NewReviewID;
    ELSE
        SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewReviewID;
END;
GO
