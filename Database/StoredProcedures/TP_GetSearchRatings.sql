-- Review counts and average ratings for the restaurants in a comma-separated list of IDs (the search result cards).
CREATE PROCEDURE TP_GetSearchRatings
    @RestaurantIDs VARCHAR(MAX)
AS
BEGIN
    SELECT r.RestaurantID,
           COUNT(v.ReviewID) AS ReviewCount,
           AVG(CAST(v.FoodRating AS FLOAT))       AS AvgFood,
           AVG(CAST(v.ServiceRating AS FLOAT))    AS AvgService,
           AVG(CAST(v.AtmosphereRating AS FLOAT)) AS AvgAtmosphere,
           AVG(CAST(v.PriceRating AS FLOAT))      AS AvgPrice,
           AVG(CASE WHEN v.AtmosphereRating IS NULL
                    THEN (v.FoodRating + v.ServiceRating) / 2.0
                    ELSE (v.FoodRating + v.ServiceRating + v.AtmosphereRating) / 3.0 END) AS AvgOverall
    FROM TP_Restaurants r
    LEFT JOIN TP_Reviews v ON v.RestaurantID = r.RestaurantID
    WHERE r.RestaurantID IN (SELECT value FROM STRING_SPLIT(@RestaurantIDs, ','))
    GROUP BY r.RestaurantID;
END;
GO
