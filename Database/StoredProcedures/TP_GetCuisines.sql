CREATE PROCEDURE TP_GetCuisines
AS
BEGIN
    SELECT DISTINCT RestaurantCuisine
    FROM TP_Restaurants
    ORDER BY RestaurantCuisine;
END;
GO
