-- One restaurant's reviews grouped by the month they were posted: the month, the average overall rating
-- and how many reviews, oldest month first (for the Rating trend chart on the profile).
-- Overall uses the same formula as TP_GetSearchRatings: the average of Food, Service and Atmosphere
-- (Food and Service only for older reviews with no Atmosphere rating).
CREATE PROCEDURE TP_GetMonthlyRatings
    @RestaurantID INT
AS
BEGIN
    SELECT YEAR(ReviewDate) AS ReviewYear,
           MONTH(ReviewDate) AS ReviewMonth,
           AVG(CASE WHEN AtmosphereRating IS NULL
                    THEN (FoodRating + ServiceRating) / 2.0
                    ELSE (FoodRating + ServiceRating + AtmosphereRating) / 3.0 END) AS AvgOverall,
           COUNT(*) AS ReviewCount
    FROM TP_Reviews
    WHERE RestaurantID = @RestaurantID
    GROUP BY YEAR(ReviewDate), MONTH(ReviewDate)
    ORDER BY ReviewYear, ReviewMonth;
END;
GO
