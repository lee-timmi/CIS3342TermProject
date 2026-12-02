-- Deletes a review, only if this user wrote it.
CREATE PROCEDURE TP_DeleteReview
    @ReviewID INT,
    @UserID INT
AS
BEGIN
    DELETE FROM TP_Reviews
    WHERE ReviewID = @ReviewID AND UserID = @UserID;
END;
GO
