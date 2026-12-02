CREATE PROCEDURE TP_GetReviewPhoto
    @ReviewID INT
AS
BEGIN
    SELECT ReviewImage, ReviewImageType
    FROM TP_Reviews
    WHERE ReviewID = @ReviewID AND ReviewImage IS NOT NULL;
END;
GO
