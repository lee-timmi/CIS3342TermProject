-- The best-rated restaurants in a city (highest average overall rating first), with each one's logo.
CREATE PROCEDURE TP_GetTopRated
    @City  VARCHAR(100),
    @State VARCHAR(50),
    @Count INT
AS
BEGIN
    SELECT TOP (@Count)
           r.RestaurantID, r.RestaurantName, r.RestaurantCuisine, r.RestaurantDescription,
           r.RestaurantAddress, r.RestaurantCity, r.RestaurantState, r.RestaurantZipCode,
           (SELECT TOP 1 p.ImageID FROM TP_RestaurantPhotos p
            WHERE p.RestaurantID = r.RestaurantID AND p.ImageCategory = 'Logo') AS LogoImageID,
           COUNT(v.ReviewID) AS ReviewCount,
           AVG(CAST(v.FoodRating AS FLOAT))       AS AvgFood,
           AVG(CAST(v.ServiceRating AS FLOAT))    AS AvgService,
           AVG(CAST(v.AtmosphereRating AS FLOAT)) AS AvgAtmosphere,
           AVG(CAST(v.PriceRating AS FLOAT))      AS AvgPrice,
           AVG(CASE WHEN v.AtmosphereRating IS NULL
                    THEN (v.FoodRating + v.ServiceRating) / 2.0
                    ELSE (v.FoodRating + v.ServiceRating + v.AtmosphereRating) / 3.0 END) AS AvgOverall
    FROM TP_Restaurants r
    JOIN TP_Reviews v ON v.RestaurantID = r.RestaurantID
    WHERE r.RestaurantCity = @City AND r.RestaurantState = @State
    GROUP BY r.RestaurantID, r.RestaurantName, r.RestaurantCuisine, r.RestaurantDescription,
             r.RestaurantAddress, r.RestaurantCity, r.RestaurantState, r.RestaurantZipCode
    ORDER BY AvgOverall DESC, ReviewCount DESC, r.RestaurantName;
END;
GO
