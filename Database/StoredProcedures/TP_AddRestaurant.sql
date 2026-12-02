-- Returns the new RestaurantID, or 0 if this rep already has a restaurant.
CREATE PROCEDURE TP_AddRestaurant
    @RepresentativeUserID INT,
    @RestaurantName VARCHAR(100),
    @RestaurantAddress VARCHAR(200),
    @RestaurantCity VARCHAR(100),
    @RestaurantState VARCHAR(50),
    @RestaurantZipCode VARCHAR(20),
    @RestaurantCuisine VARCHAR(50),
    @RestaurantDescription VARCHAR(MAX),
    @RestaurantWebsite VARCHAR(200),
    @RestaurantSocialMedia VARCHAR(200),
    @RestaurantPhone VARCHAR(20),
    @RestaurantOwner VARCHAR(100)
AS
BEGIN
    IF EXISTS (SELECT 1 FROM TP_Restaurants WHERE RepresentativeUserID = @RepresentativeUserID)
    BEGIN
        SELECT 0 AS NewRestaurantID;
        RETURN;
    END;

    INSERT INTO TP_Restaurants (RepresentativeUserID, RestaurantName, RestaurantAddress, RestaurantCity,
        RestaurantState, RestaurantZipCode, RestaurantCuisine, RestaurantDescription, RestaurantWebsite,
        RestaurantSocialMedia, RestaurantPhone, RestaurantOwner)
    VALUES (@RepresentativeUserID, @RestaurantName, @RestaurantAddress, @RestaurantCity,
        @RestaurantState, @RestaurantZipCode, @RestaurantCuisine, @RestaurantDescription, @RestaurantWebsite,
        @RestaurantSocialMedia, @RestaurantPhone, @RestaurantOwner);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewRestaurantID;
END;
GO
