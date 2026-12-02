-- Every state and city with restaurants, and how many are in each (the State and City dropdowns).
CREATE PROCEDURE TP_GetLocations
AS
BEGIN
    SELECT r.RestaurantState, r.RestaurantCity,
           COUNT(*) AS CityCount,
           (SELECT COUNT(*) FROM TP_Restaurants s
            WHERE s.RestaurantState = r.RestaurantState) AS StateCount
    FROM TP_Restaurants r
    GROUP BY r.RestaurantState, r.RestaurantCity
    ORDER BY r.RestaurantState, r.RestaurantCity;
END;
GO
