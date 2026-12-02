-- One restaurant's details.
CREATE PROCEDURE TP_GetRestaurantByID
    @RestaurantID INT
AS
BEGIN
    SELECT RestaurantID, RepresentativeUserID, RestaurantName, RestaurantAddress,
           RestaurantCity, RestaurantState, RestaurantZipCode, RestaurantCuisine,
           RestaurantDescription, RestaurantWebsite, RestaurantSocialMedia,
           RestaurantPhone, RestaurantOwner
    FROM TP_Restaurants
    WHERE RestaurantID = @RestaurantID;
END;
GO
