-- Deletes one photo only if it belongs to this restaurant AND this rep owns the restaurant.
CREATE PROCEDURE TP_DeleteRestaurantPhoto
    @ImageID INT,
    @RestaurantID INT,
    @RepresentativeUserID INT
AS
BEGIN
    DELETE p
    FROM TP_RestaurantPhotos p
    JOIN TP_Restaurants r ON r.RestaurantID = p.RestaurantID
    WHERE p.ImageID = @ImageID
      AND p.RestaurantID = @RestaurantID
      AND r.RepresentativeUserID = @RepresentativeUserID;
END;
GO
