-- Removes a user's draft for one restaurant (after they post the review, or click Discard draft).
CREATE PROCEDURE TP_DeleteReviewDraft
    @UserID INT,
    @RestaurantID INT
AS
BEGIN
    DELETE FROM TP_ReviewDrafts
    WHERE UserID = @UserID AND RestaurantID = @RestaurantID;
END;
GO
