-- Saves a rep's public response to one review, with today's date.
-- Only changes the review if it is on a restaurant this rep owns (0 rows affected otherwise).
-- A blank response clears the response.
-- Came from Project 2: SaveReviewResponse.
CREATE PROCEDURE TP_SaveResponse
    @ReviewID INT,
    @RepresentativeUserID INT,
    @ResponseText VARCHAR(MAX)
AS
BEGIN
    UPDATE v
    SET ResponseText = NULLIF(@ResponseText, ''),
        ResponseDate = CASE WHEN @ResponseText = '' THEN NULL ELSE GETDATE() END
    FROM TP_Reviews v
    JOIN TP_Restaurants r ON r.RestaurantID = v.RestaurantID
    WHERE v.ReviewID = @ReviewID
      AND r.RepresentativeUserID = @RepresentativeUserID;
END;
GO
