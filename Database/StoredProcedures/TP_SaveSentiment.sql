-- Saves one review's sentiment label ("Positive" or "Negative"). A blank label is saved as NULL.
CREATE PROCEDURE TP_SaveSentiment
    @ReviewID INT,
    @Sentiment VARCHAR(10)
AS
BEGIN
    UPDATE TP_Reviews
    SET Sentiment = NULLIF(@Sentiment, '')
    WHERE ReviewID = @ReviewID;
END;
GO
