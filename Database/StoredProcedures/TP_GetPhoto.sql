-- One restaurant photo's image data and type (to show it on a page).
CREATE PROCEDURE TP_GetPhoto
    @ImageID INT
AS
BEGIN
    SELECT ImageData, ImageContentType
    FROM TP_RestaurantPhotos
    WHERE ImageID = @ImageID;
END;
GO
