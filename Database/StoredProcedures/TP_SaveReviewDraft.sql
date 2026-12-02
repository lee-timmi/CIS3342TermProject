-- Saves a user's draft for one restaurant: updates their row if they have one, otherwise adds it.
-- Same idea as TP_SaveUserHistory.
CREATE PROCEDURE TP_SaveReviewDraft
    @UserID INT,
    @RestaurantID INT,
    @DraftJson VARCHAR(MAX)
AS
BEGIN
    IF EXISTS (SELECT 1 FROM TP_ReviewDrafts WHERE UserID = @UserID AND RestaurantID = @RestaurantID)
        UPDATE TP_ReviewDrafts
        SET DraftJson = @DraftJson, SavedDate = GETDATE()
        WHERE UserID = @UserID AND RestaurantID = @RestaurantID;
    ELSE
        INSERT INTO TP_ReviewDrafts (UserID, RestaurantID, DraftJson)
        VALUES (@UserID, @RestaurantID, @DraftJson);
END;
GO
