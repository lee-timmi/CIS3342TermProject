-- Adds one Helpful or Not helpful vote to a review. One procedure instead of Project 2's
-- AddHelpfulVote + AddNotHelpfulVote: @Helpful = 1 adds to HelpfulCount, 0 adds to NotHelpfulCount.
-- The row count it returns is 0 when there's no such review.
-- Standard T-SQL (CASE expression), not in the textbooks.
CREATE PROCEDURE TP_AddReviewVote
    @ReviewID INT,
    @Helpful BIT
AS
BEGIN
    UPDATE TP_Reviews
    SET HelpfulCount    = HelpfulCount    + CASE WHEN @Helpful = 1 THEN 1 ELSE 0 END,
        NotHelpfulCount = NotHelpfulCount + CASE WHEN @Helpful = 1 THEN 0 ELSE 1 END
    WHERE ReviewID = @ReviewID;
END
GO
