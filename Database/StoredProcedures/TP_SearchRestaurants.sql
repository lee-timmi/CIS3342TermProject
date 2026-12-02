-- Restaurants that match the chosen cuisines, city and state (a blank means "any"), A to Z, with each one's logo.
CREATE PROCEDURE TP_SearchRestaurants
    @Cuisines VARCHAR(MAX),
    @City     VARCHAR(100),
    @State    VARCHAR(50)
AS
BEGIN
    SELECT r.RestaurantID, r.RestaurantName, r.RestaurantCuisine, r.RestaurantDescription,
           r.RestaurantAddress, r.RestaurantCity, r.RestaurantState, r.RestaurantZipCode,
           (SELECT TOP 1 p.ImageID FROM TP_RestaurantPhotos p
            WHERE p.RestaurantID = r.RestaurantID AND p.ImageCategory = 'Logo') AS LogoImageID
    FROM TP_Restaurants r
    WHERE (@Cuisines = '' OR r.RestaurantCuisine IN (SELECT value FROM STRING_SPLIT(@Cuisines, ',')))
      AND (@City  = '' OR r.RestaurantCity  = @City)
      AND (@State = '' OR r.RestaurantState = @State)
    ORDER BY r.RestaurantName;
END;
GO
