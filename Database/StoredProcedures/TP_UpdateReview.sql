-- Saves changes to a review, only if this user wrote it. Can remove its photo; clears the sentiment label so it is labeled again.
CREATE PROCEDURE TP_UpdateReview
    @ReviewID INT,
    @UserID INT,
    @ReviewText VARCHAR(MAX),
    @FoodRating INT,
    @ServiceRating INT,
    @AtmosphereRating INT,
    @PriceRating INT,
    @VisitDateTime DATETIME,
    @RemovePhoto BIT
AS
BEGIN
 UPDATE TP_Reviews
    SET ReviewText = @ReviewText,
        FoodRating = @FoodRating,
        ServiceRating = @ServiceRating,
        AtmosphereRating = @AtmosphereRating,
        PriceRating = @PriceRating,
        VisitDateTime = @VisitDateTime,
        ReviewImage = CASE WHEN @RemovePhoto = 1 THEN NULL ELSE ReviewImage END,
        ReviewImageType = CASE WHEN @RemovePhoto = 1 THEN NULL ELSE ReviewImageType END,
        Sentiment = NULL
    WHERE ReviewID = @ReviewID AND UserID = @UserID;
END;
GO
