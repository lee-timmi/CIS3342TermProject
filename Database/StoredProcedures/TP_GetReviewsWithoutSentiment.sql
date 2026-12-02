-- Every review that has no sentiment label yet (older reviews, or any that were saved without one).
CREATE PROCEDURE TP_GetReviewsWithoutSentiment
AS
BEGIN
    SELECT ReviewID, ReviewText
    FROM TP_Reviews
    WHERE Sentiment IS NULL;
END;
GO
