-- Every review that has no sentiment label yet (Project 2 reviews, or any that were saved without one).
CREATE PROCEDURE TP_GetReviewsWithoutSentiment
AS
BEGIN
    SELECT ReviewID, ReviewText
    FROM TP_Reviews
    WHERE Sentiment IS NULL;
END;
GO
