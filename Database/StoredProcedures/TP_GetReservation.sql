-- One reservation, only if it is on this rep's restaurant (no rows otherwise).
-- Used to load the customer's details before confirming, changing or cancelling, so the email has them.
-- Came from Project 2: GetReservationForRep.
CREATE PROCEDURE TP_GetReservation
    @ReservationID INT,
    @RepresentativeUserID INT
AS
BEGIN
    SELECT v.ReservationID, v.RestaurantID, r.RestaurantName, v.UserID, v.ContactName, v.ContactPhone,
           v.ContactEmail, v.ReservationDateTime, v.PartySize, v.SpecialRequests, v.Status
    FROM TP_Reservations v
    JOIN TP_Restaurants r ON r.RestaurantID = v.RestaurantID
    WHERE v.ReservationID = @ReservationID
      AND r.RepresentativeUserID = @RepresentativeUserID;
END;
GO
