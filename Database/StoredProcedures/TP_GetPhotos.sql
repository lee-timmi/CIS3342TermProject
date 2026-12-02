-- One restaurant's photos: logo first, then profile, then the gallery.
CREATE PROCEDURE TP_GetPhotos
    @RestaurantID INT
AS
BEGIN
    SELECT ImageID, Caption, ImageCategory
    FROM TP_RestaurantPhotos
    WHERE RestaurantID = @RestaurantID
    ORDER BY CASE ImageCategory WHEN 'Logo' THEN 0 WHEN 'Profile' THEN 1 ELSE 2 END, ImageID;
END;
GO
