-- The rep's restaurant for the dashboard, with its review count, reviews needing a response, and pending reservations.
CREATE PROCEDURE TP_GetRepRestaurant
    @RepresentativeUserID INT
AS
BEGIN
    SELECT r.RestaurantID, r.RestaurantName, r.RestaurantCuisine,
           r.RestaurantCity, r.RestaurantState,
           (SELECT COUNT(*) FROM TP_Reviews v
             WHERE v.RestaurantID = r.RestaurantID) AS ReviewCount,
           (SELECT COUNT(*) FROM TP_Reviews v
             WHERE v.RestaurantID = r.RestaurantID
               AND v.ResponseText IS NULL) AS NeedsResponse,
           (SELECT COUNT(*) FROM TP_Reservations s
             WHERE s.RestaurantID = r.RestaurantID
               AND s.Status = 'Pending') AS PendingReservations
    FROM TP_Restaurants r
    WHERE r.RepresentativeUserID = @RepresentativeUserID
    ORDER BY r.RestaurantName;
END;
GO
