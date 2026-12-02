-- Returns a user's saved draft JSON for one restaurant (no rows = no draft).
CREATE PROCEDURE TP_GetReviewDraft
    @UserID INT,
    @RestaurantID INT
AS
BEGIN
    SELECT DraftJson, SavedDate
    FROM TP_ReviewDrafts
    WHERE UserID = @UserID AND RestaurantID = @RestaurantID;
END;
GO
