-- Saves a new date/time, party size and status. Only changes it if the reservation is on this rep's restaurant.
-- Came from Project 2: UpdateReservation.
CREATE PROCEDURE TP_UpdateReservation
    @ReservationID INT,
    @RepresentativeUserID INT,
    @ReservationDateTime DATETIME,
    @PartySize INT,
    @Status VARCHAR(20)
AS
BEGIN
    UPDATE v
    SET ReservationDateTime = @ReservationDateTime,
        PartySize = @PartySize,
        Status = @Status
    FROM TP_Reservations v
    JOIN TP_Restaurants r ON r.RestaurantID = v.RestaurantID
    WHERE v.ReservationID = @ReservationID
      AND r.RepresentativeUserID = @RepresentativeUserID;
END;
GO
