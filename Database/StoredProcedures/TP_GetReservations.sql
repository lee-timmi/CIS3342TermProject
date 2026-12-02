-- Every reservation for the rep's restaurant: upcoming ones first (soonest first), then past ones (most recent first).
-- Came from Project 2: GetReservationsForRep.
CREATE PROCEDURE TP_GetReservations
    @RepresentativeUserID INT
AS
BEGIN
    SELECT v.ReservationID, v.RestaurantID, r.RestaurantName, v.ContactName, v.ContactPhone, v.ContactEmail,
           v.ReservationDateTime, v.PartySize, v.SpecialRequests, v.Status, v.CreatedDate,
           CASE WHEN v.ReservationDateTime >= GETDATE() THEN 1 ELSE 0 END AS IsUpcoming
    FROM TP_Reservations v
    JOIN TP_Restaurants r ON r.RestaurantID = v.RestaurantID
    WHERE r.RepresentativeUserID = @RepresentativeUserID
    ORDER BY CASE WHEN v.ReservationDateTime >= GETDATE() THEN 0 ELSE 1 END,
             CASE WHEN v.ReservationDateTime >= GETDATE() THEN v.ReservationDateTime END ASC,
             v.ReservationDateTime DESC;
END;
GO
