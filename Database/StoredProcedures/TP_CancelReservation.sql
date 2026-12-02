-- Sets a reservation to Cancelled (the row is kept, so it stays in the rep's history).
-- Only changes it if the reservation is on this rep's restaurant.
CREATE PROCEDURE TP_CancelReservation
    @ReservationID INT,
    @RepresentativeUserID INT
AS
BEGIN
    UPDATE v
    SET Status = 'Cancelled'
    FROM TP_Reservations v
    JOIN TP_Restaurants r ON r.RestaurantID = v.RestaurantID
    WHERE v.ReservationID = @ReservationID
      AND r.RepresentativeUserID = @RepresentativeUserID;
END;
GO
